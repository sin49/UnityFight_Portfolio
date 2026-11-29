-- v2 스키마: 기존 테이블(accountinfojson, dailyshopdb, accountdailyshopdb)은 그대로 두고 옆에 새로 만든다.
-- 원칙: 서버가 판단·조회·부분 수정하는 데이터 = 행/컬럼, 통째로 읽고 쓰는 스냅샷 = JSON.
-- 여러 번 실행해도 안전 (IF NOT EXISTS). 2026-11-29, Claude 작성.

USE `01database`;

-- 계정 기본 정보: JSON 안에 있던 스칼라 값을 컬럼으로
CREATE TABLE IF NOT EXISTS `account` (
  `uid`             VARCHAR(12)  NOT NULL,
  `username`        VARCHAR(32)  NOT NULL,
  `account_lv`      INT          NOT NULL DEFAULT 1,
  `exp`             INT          NOT NULL DEFAULT 0,
  `max_exp`         INT          NOT NULL DEFAULT 100,
  `stamina`         INT          NOT NULL DEFAULT 0,
  `max_stamina`     INT          NOT NULL DEFAULT 30,
  `stamina_timer`   FLOAT        NOT NULL DEFAULT 0,
  `star_character`  VARCHAR(16)  NULL,
  `max_stage_clear` VARCHAR(32)  NULL,
  `tutorial_clear1` BOOLEAN      NOT NULL DEFAULT FALSE,
  `tutorial_clear2` BOOLEAN      NOT NULL DEFAULT FALSE,
  `last_connect`    DATETIME     NULL,
  `created_at`      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at`      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`uid`),
  KEY `idx_account_username` (`username`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- 보유 캐릭터: 한 캐릭터 = 한 행 (PvP 방어덱 검증, 성장 부분 저장)
CREATE TABLE IF NOT EXISTS `account_character` (
  `uid`          VARCHAR(12) NOT NULL,
  `character_id` VARCHAR(16) NOT NULL,
  `lv`           INT         NOT NULL DEFAULT 1,
  `exp`          INT         NOT NULL DEFAULT 0,
  `grade`        TINYINT     NOT NULL DEFAULT 1,
  `special_lv`   INT         NOT NULL DEFAULT 1,
  `skill_lv`     LONGTEXT    NOT NULL DEFAULT '[1]' CHECK (json_valid(`skill_lv`)),  -- 스킬 수가 캐릭터마다 달라 작은 배열은 JSON 유지
  `locked`       BOOLEAN     NOT NULL DEFAULT TRUE,
  PRIMARY KEY (`uid`, `character_id`),
  CONSTRAINT `fk_character_account` FOREIGN KEY (`uid`) REFERENCES `account` (`uid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- 보유 아이템·재화: BIGINT + 음수 금지 (패킷 16비트 잘림 문제와 별개로 DB는 큰 값을 안전하게 보관)
CREATE TABLE IF NOT EXISTS `account_item` (
  `uid`     VARCHAR(12) NOT NULL,
  `item_id` VARCHAR(16) NOT NULL,
  `amount`  BIGINT      NOT NULL DEFAULT 0 CHECK (`amount` >= 0),
  PRIMARY KEY (`uid`, `item_id`),
  CONSTRAINT `fk_item_account` FOREIGN KEY (`uid`) REFERENCES `account` (`uid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- 스테이지 진행: 미션 3개 클리어 여부를 비트로 (bit0 = 미션0 ...). 스테이지 이름은 마스터 데이터라 저장 안 함
CREATE TABLE IF NOT EXISTS `account_stage` (
  `uid`          VARCHAR(12) NOT NULL,
  `stage_id`     VARCHAR(32) NOT NULL,
  `unlocked`     BOOLEAN     NOT NULL DEFAULT FALSE,
  `mission_mask` TINYINT UNSIGNED NOT NULL DEFAULT 0,
  PRIMARY KEY (`uid`, `stage_id`),
  CONSTRAINT `fk_stage_account` FOREIGN KEY (`uid`) REFERENCES `account` (`uid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- 상점 상품 원본 (dailyshopdb와 같은 내용, 이름만 정리)
CREATE TABLE IF NOT EXISTS `shop_item` (
  `id`           INT         NOT NULL AUTO_INCREMENT,
  `item_id`      VARCHAR(16) NOT NULL,
  `amount`       INT         NOT NULL,
  `cost_item_id` VARCHAR(16) NOT NULL,
  `price`        INT         NOT NULL,
  `weight`       TINYINT     NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- 유저별 오늘의 상점: shop_date로 "오늘 것인지" 판단 → DB 이벤트 스케줄러에 의존하지 않음
CREATE TABLE IF NOT EXISTS `account_daily_shop` (
  `uid`          VARCHAR(12) NOT NULL,
  `shop_date`    DATE        NOT NULL,
  `reroll_count` INT         NOT NULL DEFAULT 0,
  `items`        LONGTEXT    NOT NULL CHECK (json_valid(`items`)),   -- 그날 뽑힌 목록 스냅샷
  PRIMARY KEY (`uid`),
  CONSTRAINT `fk_daily_shop_account` FOREIGN KEY (`uid`) REFERENCES `account` (`uid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- 비동기 PvP 방어덱: 덱은 저장 시점 스냅샷(JSON), 전적은 정렬·조회용 컬럼
CREATE TABLE IF NOT EXISTS `pvp_defense` (
  `uid`        VARCHAR(12) NOT NULL,
  `deck`       LONGTEXT    NOT NULL CHECK (json_valid(`deck`)),
  `win`        INT         NOT NULL DEFAULT 0,
  `lose`       INT         NOT NULL DEFAULT 0,
  `updated_at` DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`uid`),
  KEY `idx_pvp_updated` (`updated_at`),
  CONSTRAINT `fk_pvp_account` FOREIGN KEY (`uid`) REFERENCES `account` (`uid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
