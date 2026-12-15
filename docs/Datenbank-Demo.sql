-- Nur lesende Demo-Abfragen für SQLite.
-- Keine echten Zugangsdaten und keine Änderungsbefehle.

SELECT Id, Room, ReporterName, Category, Description, Status
FROM Incidents
ORDER BY Id DESC;

SELECT Status, COUNT(*) AS Anzahl
FROM Incidents
GROUP BY Status;

