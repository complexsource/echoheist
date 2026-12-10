using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;
using ShadowRunner;

// One local SQLite database. A transaction spans each multi-row mutation, never a network request or replay.
sealed class Database : IDisposable {
    readonly SqliteConnection db;
    public Database(string path){
        Directory.CreateDirectory(path);
        db=new(new SqliteConnectionStringBuilder { DataSource=Path.Combine(path,"echo.db"),ForeignKeys=true,Pooling=false }.ToString());
        db.Open();
        Exec("""
          PRAGMA journal_mode=WAL;
          PRAGMA secure_delete=ON;
          CREATE TABLE IF NOT EXISTS players(
            id TEXT PRIMARY KEY,name TEXT NOT NULL,avatar INTEGER DEFAULT 0,save TEXT,rev INTEGER DEFAULT 0,
            login INTEGER DEFAULT -1,streak INTEGER DEFAULT 0,loginTotal INTEGER DEFAULT 0,
            recovery TEXT UNIQUE,recoveryUntil INTEGER,invite TEXT UNIQUE,inviteUntil INTEGER);
          CREATE TABLE IF NOT EXISTS sessions(hash TEXT PRIMARY KEY,id TEXT REFERENCES players ON DELETE CASCADE,expires INTEGER NOT NULL);
          CREATE TABLE IF NOT EXISTS providers(provider TEXT,sub TEXT,id TEXT REFERENCES players ON DELETE CASCADE,
            PRIMARY KEY(provider,sub),UNIQUE(provider,id));
          CREATE TABLE IF NOT EXISTS friends(a TEXT REFERENCES players ON DELETE CASCADE,b TEXT REFERENCES players ON DELETE CASCADE,
            confirmed INTEGER DEFAULT 0,PRIMARY KEY(a,b));
          CREATE TABLE IF NOT EXISTS scores(id TEXT REFERENCES players ON DELETE CASCADE,level INTEGER,mode INTEGER,kind TEXT,
            period INTEGER,points INTEGER,ms INTEGER,tape TEXT,fast INTEGER,version INTEGER,
            PRIMARY KEY(id,level,mode,kind,period,fast,version));
          CREATE INDEX IF NOT EXISTS category ON scores(version,kind,period,mode,level,fast,points);
          CREATE TABLE IF NOT EXISTS challenges(sender TEXT REFERENCES players ON DELETE CASCADE,recipient TEXT REFERENCES players ON DELETE CASCADE,
            level INTEGER,mode INTEGER,points INTEGER,ms INTEGER,tape TEXT,expires INTEGER,version INTEGER,
            PRIMARY KEY(sender,recipient,level,mode));
          CREATE TABLE IF NOT EXISTS wins(id TEXT REFERENCES players ON DELETE CASCADE,day INTEGER,level INTEGER,kind TEXT,clean INTEGER,echo INTEGER,
            PRIMARY KEY(id,day,level,kind));
          """);
        Exec("DELETE FROM sessions WHERE expires < $0; DELETE FROM challenges WHERE expires<$0",Now);
    }
    public static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static string Key(int bytes=32)=>Convert.ToHexString(RandomNumberGenerator.GetBytes(bytes));
    public static string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
    SqliteCommand Cmd(string sql,object[] values){
        var c=db.CreateCommand();c.CommandText=sql;
        for(int i=0;i<values.Length;i++)c.Parameters.AddWithValue("$"+i,values[i]??DBNull.Value);
        return c;
    }
    public int Exec(string sql,params object[] v){using var c=Cmd(sql,v);return c.ExecuteNonQuery();}
    public string Val(string sql,params object[] v){using var c=Cmd(sql,v);var result=c.ExecuteScalar();return result is DBNull?null:result?.ToString();}
    public List<T> Rows<T>(string sql,Func<SqliteDataReader,T> read,params object[] v){
        using var c=Cmd(sql,v);using var r=c.ExecuteReader();var result=new List<T>();
        while(r.Read())result.Add(read(r));return result;
    }
    public T Write<T>(Func<T> f){
        lock(this){
            using var tx=db.BeginTransaction();
            var result=f();tx.Commit();return result;
        }
    }
    public string NewPlayer(){
        var id=Key(8);
        Exec("INSERT INTO players(id,name) VALUES($0,$1)",id,"Runner "+id[..4]);
        return id;
    }
    public string Login(string id,string key=null){
        key??=Key();
        Exec("INSERT INTO sessions VALUES($0,$1,$2)",Hash(key),id,Now+86400L*180);
        return key;
    }
    public string User(string key)=>Val("SELECT id FROM sessions WHERE hash=$0 AND expires>$1",Hash(key),Now);
    public bool Friends(string id,string other)=>Val("SELECT 1 FROM friends WHERE confirmed=1 AND ((a=$0 AND b=$1) OR (a=$1 AND b=$0))",id,other)!=null;
    public object Me(string id,bool google,bool apple){
        int day=HeistRules.Today,week=HeistProfile.WeekOf(day),season=week/4;
        int Count(string where,int since)=>int.Parse(Val("SELECT count(DISTINCT level) FROM wins WHERE id=$0 AND day>=$1 AND "+where,id,since));
        return Rows("SELECT name,avatar,rev,login,streak,loginTotal FROM players WHERE id=$0",r=>new{
            id,name=r.GetString(0),avatar=r.GetInt32(1),revision=r.GetInt32(2),lastLogin=r.GetInt32(3),streak=r.GetInt32(4),total=r.GetInt32(5),
            day,week,season,daily=HeistRules.DailyVault(day),google,apple,
            googleLinked=Val("SELECT 1 FROM providers WHERE id=$0 AND provider='Google'",id)!=null,
            appleLinked=Val("SELECT 1 FROM providers WHERE id=$0 AND provider='Apple'",id)!=null,
            wins=Count("1",week*7-2),clean=Count("clean=1",week*7-2),echo=Count("echo=1",week*7-2),
            seasonWins=Count("1",season*28-2)
        },id).Single();
    }
    public void Dispose()=>db.Dispose();
}
