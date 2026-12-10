CREATE TABLE IF NOT EXISTS players (
 id CHAR(16) PRIMARY KEY, name VARCHAR(16) NOT NULL, avatar TINYINT DEFAULT 0, save MEDIUMTEXT, rev INT DEFAULT 0,
 login INT DEFAULT -1, streak INT DEFAULT 0, loginTotal INT DEFAULT 0,
 recovery CHAR(64) UNIQUE, recoveryUntil BIGINT, invite CHAR(64) UNIQUE, inviteUntil BIGINT,
 created BIGINT, lastSeen BIGINT, hidden TINYINT NOT NULL DEFAULT 0,
 INDEX activity(lastSeen), INDEX creation(created), INDEX by_name(name)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS sessions (
 hash CHAR(64) PRIMARY KEY,id CHAR(16) NOT NULL, expires BIGINT NOT NULL, INDEX expired(expires),
 FOREIGN KEY(id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS providers (
 provider VARCHAR(10), sub CHAR(64), id CHAR(16) NOT NULL, PRIMARY KEY(provider,sub), UNIQUE(provider,id),
 FOREIGN KEY(id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS friends (
 a CHAR(16), b CHAR(16), confirmed TINYINT DEFAULT 0, PRIMARY KEY(a,b),
 FOREIGN KEY(a) REFERENCES players(id) ON DELETE CASCADE, FOREIGN KEY(b) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS scores (
 id CHAR(16), level TINYINT, mode TINYINT, kind VARCHAR(10), period INT, points INT, ms INT, tape MEDIUMTEXT,
 fast TINYINT, version INT, PRIMARY KEY(id,level,mode,kind,period,fast,version),
 INDEX category(version,kind,period,mode,level,fast,points), FOREIGN KEY(id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS challenges (
 sender CHAR(16), recipient CHAR(16), level TINYINT, mode TINYINT, points INT, ms INT, tape MEDIUMTEXT,
 expires BIGINT, version INT, PRIMARY KEY(sender,recipient,level,mode), INDEX expired(expires),
 FOREIGN KEY(sender) REFERENCES players(id) ON DELETE CASCADE, FOREIGN KEY(recipient) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS wins (
 id CHAR(16), day INT, level TINYINT, kind VARCHAR(10), clean TINYINT, echo TINYINT, PRIMARY KEY(id,day,level,kind),
 INDEX played(day,level), FOREIGN KEY(id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS admin_sessions (
 hash CHAR(64) PRIMARY KEY, fingerprint CHAR(64) NOT NULL, expires BIGINT NOT NULL, INDEX expired(expires)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS moderation (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, player CHAR(16), atTime BIGINT NOT NULL, hidden TINYINT NOT NULL, reason VARCHAR(140) NOT NULL,
 FOREIGN KEY(player) REFERENCES players(id) ON DELETE SET NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS login_codes (
 hash CHAR(64) PRIMARY KEY, provider VARCHAR(10), sub CHAR(64), expires BIGINT NOT NULL, INDEX expired(expires)
) ENGINE=InnoDB;
