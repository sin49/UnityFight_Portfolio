-- v1(JSON) 과 v2(테이블)가 같은 내용인지 비교. 모든 diff 열이 0이면 일치. 2026-11-29, Claude 작성.
USE `01database`;
SELECT
  (SELECT COUNT(*) FROM accountinfojson) - (SELECT COUNT(*) FROM account)                                   AS account_diff,
  (SELECT COALESCE(SUM(JSON_LENGTH(accountjson,'$.Characterlist')),0) FROM accountinfojson)
    - (SELECT COUNT(*) FROM account_character)                                                              AS character_diff,
  (SELECT COUNT(*) FROM accountinfojson v, JSON_TABLE(v.accountjson,'$.Itemlist[*]' COLUMNS(i VARCHAR(16) PATH '$.Itemid')) t)
    - (SELECT COUNT(*) FROM account_item)                                                                   AS item_slot_diff,
  (SELECT COUNT(*) FROM accountinfojson v, JSON_TABLE(v.accountjson,'$.Stagelist[*].stagemission[*]' COLUMNS(c VARCHAR(5) PATH '$.Clear')) m WHERE m.c='true')
    - (SELECT COALESCE(SUM(BIT_COUNT(mission_mask)),0) FROM account_stage)                                 AS cleared_mission_diff,
  (SELECT COUNT(*) FROM account_character c JOIN accountinfojson v ON v.UID=c.uid,
     JSON_TABLE(v.accountjson,'$.Characterlist[*]' COLUMNS(n FOR ORDINALITY, id VARCHAR(16) PATH '$.id', lv INT PATH '$.LV', ex INT PATH '$.EXP')) j
   WHERE j.id=c.character_id AND (j.lv<>c.lv OR j.ex<>c.exp
     OR JSON_COMPACT(c.skill_lv) <> JSON_COMPACT(JSON_EXTRACT(v.accountjson, CONCAT('$.Characterlist[', j.n-1, '].skillLV')))))
                                                                                                            AS character_value_mismatch,
  (SELECT COUNT(*) FROM account a JOIN accountinfojson v ON v.UID=a.uid
   WHERE a.username <> JSON_UNQUOTE(JSON_EXTRACT(v.accountjson,'$.username'))
      OR a.exp <> JSON_EXTRACT(v.accountjson,'$._Exp') OR a.stamina <> JSON_EXTRACT(v.accountjson,'$._Stamina'))
                                                                                                            AS account_value_mismatch;
