-- Phase 3 of the messaging feature stopped sending email directly from the API
-- (EmailOutboxDispatchService now only publishes to RabbitMQ), so the outbox
-- status it sets on success changed from 'Sent' to 'Published'. The CHECK
-- constraint still only allowed the old value, so every publish attempt's
-- final UPDATE failed with a constraint violation.
ALTER TABLE dbo.EmailOutbox DROP CONSTRAINT CK_EO_Status;

ALTER TABLE dbo.EmailOutbox ADD CONSTRAINT CK_EO_Status
    CHECK (status IN ('Pending', 'Processing', 'Published', 'Failed'));
