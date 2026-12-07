-- One-time script: older rooms were created with short, guessable qr_code_token values.
-- The read-only Viewer link is built from this token, so every room needs a strong random one.
-- Run it once against the FMS database, then re-print any QR codes of the affected rooms.
UPDATE dbo.Rooms
SET qr_code_token = LOWER(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))
WHERE qr_code_token COLLATE Latin1_General_CS_AS LIKE '%[^0-9a-f]%'
   OR LEN(qr_code_token) <> 32;

-- Expect 0:
SELECT COUNT(*) AS weak_tokens_left
FROM dbo.Rooms
WHERE qr_code_token COLLATE Latin1_General_CS_AS LIKE '%[^0-9a-f]%'
   OR LEN(qr_code_token) <> 32;
