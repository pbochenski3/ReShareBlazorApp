-- Dla istniejącej bazy (jeśli nie używasz migracji EF): dodaje osobną kolumnę ostrzeżenia.
IF COL_LENGTH('AspNetUsers', 'WarningMessage') IS NULL
    ALTER TABLE AspNetUsers ADD WarningMessage nvarchar(1000) NULL;
