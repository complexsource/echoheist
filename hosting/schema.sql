CREATE TABLE IF NOT EXISTS players (
 id CHAR(16) PRIMARY KEY, name VARCHAR(16) NOT NULL, avatar TINYINT DEFAULT 0, save MEDIUMTEXT, rev INT DEFAULT 0,
 login INT DEFAULT -1, streak INT DEFAULT 0, loginTotal INT DEFAULT 0,
 recovery CHAR(64) UNIQUE, recoveryUntil BIGINT, invite CHAR(64) UNIQUE, inviteUntil BIGINT,
 created BIGINT, lastSeen BIGINT, hidden TINYINT NOT NULL DEFAULT 0,
 INDEX activity(lastSeen), INDEX creation(created), INDEX by_name(name)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS player_control (
 player CHAR(16) PRIMARY KEY, suspended TINYINT NOT NULL DEFAULT 0, revision INT UNSIGNED NOT NULL DEFAULT 0,
 authenticated BIGINT, FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS online_testers (
 player CHAR(16) PRIMARY KEY, expires BIGINT NOT NULL, INDEX expiry(expires),
 FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS player_account_audit (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, player CHAR(16), actor VARCHAR(48) NOT NULL,
 action VARCHAR(24) NOT NULL, reason VARCHAR(48) NOT NULL, occurred BIGINT NOT NULL,
 INDEX(player,seq), FOREIGN KEY(player) REFERENCES players(id) ON DELETE SET NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS service_minutes (
 minute BIGINT NOT NULL, area VARCHAR(16) NOT NULL, requests INT NOT NULL, errors INT NOT NULL, rejected INT NOT NULL,
 slow INT NOT NULL, total_ms BIGINT NOT NULL, peak_ms INT NOT NULL, PRIMARY KEY(minute,area)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS support_actions (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, player CHAR(16), actor VARCHAR(48) NOT NULL, reason VARCHAR(140) NOT NULL,
 occurred BIGINT NOT NULL, INDEX(player,seq), FOREIGN KEY(player) REFERENCES players(id) ON DELETE SET NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS tournaments (
 id VARCHAR(40) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY, title VARCHAR(52) NOT NULL, starts BIGINT NOT NULL, ends BIGINT NOT NULL,
 level TINYINT NOT NULL, mode TINYINT NOT NULL, version INT NOT NULL, coins INT NOT NULL, status VARCHAR(12) NOT NULL,
 revision INT NOT NULL, INDEX(status,ends)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS tournament_layouts (
 event_id VARCHAR(40) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY, channel VARCHAR(40) NOT NULL, revision INT NOT NULL, layout TEXT NOT NULL,
 FOREIGN KEY(event_id) REFERENCES tournaments(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS tournament_entries (
 event_id VARCHAR(40) CHARACTER SET ascii COLLATE ascii_bin NOT NULL, player CHAR(16) NOT NULL, joined BIGINT NOT NULL,
 points INT, ms INT, tape MEDIUMTEXT, place INT, excluded TINYINT DEFAULT 0, appeal VARCHAR(140), decision VARCHAR(140),
 PRIMARY KEY(event_id,player), INDEX(player,event_id), FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE,
 FOREIGN KEY(event_id) REFERENCES tournaments(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS tournament_history (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, event_id VARCHAR(40) NOT NULL, action VARCHAR(20) NOT NULL, at_time BIGINT NOT NULL,
 actor VARCHAR(48) NOT NULL, reason VARCHAR(140) NOT NULL, INDEX(event_id,seq)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS coin_ledger (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, player CHAR(16) NOT NULL, reference VARCHAR(96) NOT NULL, amount INT NOT NULL,
 source VARCHAR(20) NOT NULL, reason VARCHAR(140) NOT NULL, actor VARCHAR(48) NOT NULL, at_time BIGINT NOT NULL,
 UNIQUE(player,reference), INDEX(player,seq), INDEX(at_time,source), FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS mission_days (
 channel VARCHAR(40) NOT NULL, player CHAR(16) NOT NULL, play_day INT NOT NULL, PRIMARY KEY(player,channel,play_day),
 INDEX(channel,play_day), FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS field_rewards (
 sku VARCHAR(32) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY, title VARCHAR(32) NOT NULL, price INT NOT NULL, active TINYINT NOT NULL, revision INT NOT NULL
) ENGINE=InnoDB;
INSERT IGNORE INTO field_rewards VALUES ('junction-runner','Junction Runner',40,1,1),('vault-specialist','Vault Specialist',80,1,1);
CREATE TABLE IF NOT EXISTS player_titles (
 player CHAR(16) NOT NULL, sku VARCHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL, awarded BIGINT NOT NULL, equipped TINYINT NOT NULL DEFAULT 0,
 PRIMARY KEY(player,sku), FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS reward_rules (
 id TINYINT PRIMARY KEY, first_clear INT NOT NULL, clean_clear INT NOT NULL, revision INT NOT NULL
) ENGINE=InnoDB;
INSERT IGNORE INTO reward_rules VALUES (1,20,10,1);
CREATE TABLE IF NOT EXISTS reward_audit (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, at_time BIGINT NOT NULL, actor VARCHAR(48) NOT NULL, subject VARCHAR(48) NOT NULL,
 detail VARCHAR(160) NOT NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS content_lock (
 id TINYINT PRIMARY KEY
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS content_channels (
 id VARCHAR(40) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY, revision INT NOT NULL DEFAULT 0, live INT,
 changed BIGINT NOT NULL, INDEX(changed)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS content_revisions (
 channel VARCHAR(40) CHARACTER SET ascii COLLATE ascii_bin NOT NULL, revision INT NOT NULL, payload TEXT NOT NULL,
 editor VARCHAR(48) NOT NULL, created BIGINT NOT NULL, PRIMARY KEY(channel,revision),
 FOREIGN KEY(channel) REFERENCES content_channels(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS content_actions (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, channel VARCHAR(40) NOT NULL, revision INT, action VARCHAR(12) NOT NULL,
 editor VARCHAR(48) NOT NULL, reason VARCHAR(140) NOT NULL, changed BIGINT NOT NULL, INDEX(channel,seq)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS erased_measurements (
 digest CHAR(64) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY, expires BIGINT NOT NULL, INDEX(expires)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS measurement_streams (
 digest CHAR(64) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY, player CHAR(16), last_seen BIGINT NOT NULL, INDEX(last_seen),
 FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS gameplay_events (
 stream CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL, event_id CHAR(32) NOT NULL, run_id CHAR(32) NOT NULL, kind VARCHAR(16) NOT NULL,
 platform VARCHAR(10) NOT NULL, activity VARCHAR(10) NOT NULL, build INT NOT NULL, level TINYINT NOT NULL,
 mode TINYINT NOT NULL, zone SMALLINT NOT NULL, occurred BIGINT NOT NULL, PRIMARY KEY(stream,event_id),
 INDEX by_time(occurred,kind), INDEX vault_time(level,occurred), FOREIGN KEY(stream) REFERENCES measurement_streams(digest) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS frame_samples (
 stream CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL, event_id CHAR(32) NOT NULL, occurred BIGINT NOT NULL,
 platform VARCHAR(10) NOT NULL, build INT NOT NULL, level TINYINT NOT NULL, mode TINYINT NOT NULL, target TINYINT NOT NULL,
 frames INT NOT NULL, elapsed_ms INT NOT NULL, late_frames INT NOT NULL, PRIMARY KEY(stream,event_id),
 INDEX(occurred,platform), FOREIGN KEY(stream) REFERENCES measurement_streams(digest) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS sessions (
 hash CHAR(64) PRIMARY KEY,id CHAR(16) NOT NULL, expires BIGINT NOT NULL, INDEX expired(expires),
 FOREIGN KEY(id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS access_checks (
 nonce CHAR(64) PRIMARY KEY, browser CHAR(64) NOT NULL UNIQUE, device CHAR(64) NOT NULL,
 ticket CHAR(64) UNIQUE, subject CHAR(64), confirmed BIGINT, country CHAR(2) NOT NULL,
 threshold TINYINT NOT NULL, revision INT UNSIGNED NOT NULL, notice INT NOT NULL,
 expires BIGINT NOT NULL, INDEX expired(expires), INDEX by_subject(subject)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS online_access (
 session_hash CHAR(64) PRIMARY KEY, subject CHAR(64) NOT NULL, authority CHAR(64) NOT NULL,
 country CHAR(2) NOT NULL, threshold TINYINT NOT NULL, revision INT UNSIGNED NOT NULL,
 notice INT NOT NULL, expires BIGINT NOT NULL, INDEX expired(expires), INDEX by_subject(subject),
 FOREIGN KEY(session_hash) REFERENCES sessions(hash) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS access_revocations (
 subject CHAR(64) PRIMARY KEY, revoked BIGINT NOT NULL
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
CREATE TABLE IF NOT EXISTS moderation_actors (
 seq BIGINT PRIMARY KEY, operator_id VARCHAR(48) NOT NULL,
 FOREIGN KEY(seq) REFERENCES moderation(seq)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS mail_cooldowns (
 recipient CHAR(64) PRIMARY KEY, available BIGINT NOT NULL, INDEX available_at(available)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS sign_in_codes (
 digest CHAR(64) PRIMARY KEY, provider VARCHAR(10) NOT NULL, subject CHAR(64), session_hash CHAR(64) NOT NULL,
 expires BIGINT NOT NULL, INDEX expired(expires), FOREIGN KEY(session_hash) REFERENCES sessions(hash) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS login_codes (
 hash CHAR(64) PRIMARY KEY, provider VARCHAR(10), sub CHAR(64), expires BIGINT NOT NULL, INDEX expired(expires)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS google_signin_attempts (
 digest CHAR(64) PRIMARY KEY, device CHAR(64) NOT NULL, subject CHAR(64), expires BIGINT NOT NULL,
 INDEX expired(expires)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS player_registration (
 username VARCHAR(20) CHARACTER SET ascii COLLATE ascii_general_ci PRIMARY KEY,
 details TEXT NOT NULL, guest_digest CHAR(64) UNIQUE, player_id CHAR(16) UNIQUE,
 FOREIGN KEY(player_id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS guest_save_sessions (
 session_hash CHAR(64) PRIMARY KEY, FOREIGN KEY(session_hash) REFERENCES sessions(hash) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS google_return_flow (
 device CHAR(64) PRIMARY KEY, platform VARCHAR(8) NOT NULL, expires BIGINT NOT NULL, INDEX expired(expires)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS google_attempt_policy (
 device CHAR(64) PRIMARY KEY, details TEXT NOT NULL, expires BIGINT NOT NULL, INDEX expired(expires)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS google_profile_defaults (
 player_id CHAR(16) PRIMARY KEY,details TEXT NOT NULL,
 FOREIGN KEY(player_id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS google_pending_defaults (
 digest CHAR(64) PRIMARY KEY,details TEXT NOT NULL,expires BIGINT NOT NULL,INDEX expired(expires)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS google_save_sessions (
 session_hash CHAR(64) PRIMARY KEY, FOREIGN KEY(session_hash) REFERENCES sessions(hash) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS launch_policy (
 id TINYINT PRIMARY KEY, revision INT UNSIGNED NOT NULL, settings TEXT NOT NULL
) ENGINE=InnoDB;
INSERT IGNORE INTO launch_policy(id,revision,settings) VALUES
 (1,0,'{"countries":[],"minimumAge":18,"accounts":false,"social":false,"events":false}');
CREATE TABLE IF NOT EXISTS launch_history (
 revision INT UNSIGNED PRIMARY KEY, operator_id VARCHAR(48) NOT NULL, changed_at BIGINT NOT NULL,
 previous_settings TEXT NOT NULL, settings TEXT NOT NULL, reason VARCHAR(140) NOT NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS player_sharing (
 id CHAR(16) PRIMARY KEY, revision INT UNSIGNED NOT NULL, notice INT UNSIGNED NOT NULL,
 social TINYINT NOT NULL, rankings TINYINT NOT NULL,
 FOREIGN KEY(id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS sharing_history (
 id CHAR(16), revision INT UNSIGNED, notice INT UNSIGNED NOT NULL, changed_at BIGINT NOT NULL,
 social TINYINT NOT NULL, rankings TINYINT NOT NULL, PRIMARY KEY(id,revision),
 FOREIGN KEY(id) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS player_blocks (
 owner CHAR(16), blocked CHAR(16), created BIGINT NOT NULL, PRIMARY KEY(owner,blocked),
 FOREIGN KEY(owner) REFERENCES players(id) ON DELETE CASCADE,
 FOREIGN KEY(blocked) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS player_reports (
 ticket BIGINT AUTO_INCREMENT PRIMARY KEY, reporter CHAR(16), subject CHAR(16),
 category VARCHAR(20) NOT NULL, submitted BIGINT NOT NULL, status VARCHAR(12) NOT NULL DEFAULT 'open',
 reviewed BIGINT, reviewer VARCHAR(48), decision VARCHAR(140),
 INDEX report_queue(status,submitted), INDEX abuse_limit(reporter,submitted),
 FOREIGN KEY(reporter) REFERENCES players(id) ON DELETE SET NULL,
 FOREIGN KEY(subject) REFERENCES players(id) ON DELETE SET NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS admin_recovery_used (
 digest CHAR(64) PRIMARY KEY, used_at BIGINT NOT NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS admin_activity (
 seq BIGINT AUTO_INCREMENT PRIMARY KEY, operator_id VARCHAR(48) NOT NULL,
 action VARCHAR(32) NOT NULL, occurred BIGINT NOT NULL, INDEX recent(operator_id,occurred)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS admin_mfa (
 operator_id VARCHAR(48) PRIMARY KEY, last_step BIGINT NOT NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS admin_mail_test (
 id TINYINT PRIMARY KEY, reference VARCHAR(24) NOT NULL, operator_id VARCHAR(48) NOT NULL,
 started BIGINT NOT NULL, outcome VARCHAR(16) NOT NULL, detail VARCHAR(96) NOT NULL
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS friend_duels (
 a CHAR(16) NOT NULL, b CHAR(16) NOT NULL, room CHAR(16) NOT NULL, level TINYINT NOT NULL,
 host CHAR(16) NOT NULL, starts BIGINT NOT NULL, expires BIGINT NOT NULL, version INT NOT NULL,
 a_count TINYINT NOT NULL DEFAULT 0,b_count TINYINT NOT NULL DEFAULT 0,
 a_time INT NOT NULL DEFAULT 0,b_time INT NOT NULL DEFAULT 0,
 PRIMARY KEY(a,b), INDEX deadline(expires),
 FOREIGN KEY(a) REFERENCES players(id) ON DELETE CASCADE,
 FOREIGN KEY(b) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS arena_rooms (
 a CHAR(16) NOT NULL,b CHAR(16) NOT NULL,room CHAR(16) NOT NULL,host CHAR(16) NOT NULL,
 level TINYINT NOT NULL,version INT NOT NULL,starts BIGINT NOT NULL DEFAULT 0,expires BIGINT NOT NULL,
 a_seen BIGINT NOT NULL,b_seen BIGINT NOT NULL,a_data BLOB NOT NULL,b_data BLOB NOT NULL,
 PRIMARY KEY(a,b),UNIQUE(room),INDEX(expires),
 FOREIGN KEY(a) REFERENCES players(id) ON DELETE CASCADE,
 FOREIGN KEY(b) REFERENCES players(id) ON DELETE CASCADE
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS arena_matches (
 room CHAR(16) NOT NULL,player CHAR(16) NOT NULL,rival CHAR(16),level TINYINT NOT NULL,
 version INT NOT NULL,points INT NOT NULL,other_points INT NOT NULL,crystals INT NOT NULL,
 other_crystals INT NOT NULL,ms INT NOT NULL,coins INT NOT NULL,outcome VARCHAR(8) NOT NULL,
 reason VARCHAR(40) NOT NULL,finished BIGINT NOT NULL,
 PRIMARY KEY(room,player),INDEX(player,finished,room),INDEX(finished,room),INDEX(rival,finished),
 FOREIGN KEY(player) REFERENCES players(id) ON DELETE CASCADE,
 FOREIGN KEY(rival) REFERENCES players(id) ON DELETE SET NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS arena_rules (
 id TINYINT PRIMARY KEY,prize INT NOT NULL,revision INT NOT NULL
) ENGINE=InnoDB;
INSERT IGNORE INTO arena_rules VALUES (1,5,1);
