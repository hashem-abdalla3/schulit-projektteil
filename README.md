# SchulIT – ausgewählter Projektteil

Dieser kleine Repository-Teil dokumentiert nur den Abschnitt für das Fachgespräch:

- Meldeformular und QR-Code für Raum D1.01
- Speicherung in SQLite und einfache SQL-Abfrage
- Statusänderung im Admin-Bereich
- Test im iPhone-WLAN
- kurze Projektstruktur

Die echte lokale Datenbank, Admin-Passwörter, E-Mail-App-Passwörter,
Data-Protection-Schlüssel, IP-Adressen und Build-Ausgaben werden bewusst nicht
veröffentlicht. Dieser Ordner ist ein sicherer Dokumentations-/Codeauszug und
kein vollständiges Deployment-Paket.

## Enthaltene Dateien

`src/` enthält nur die für diesen Abschnitt relevanten C#- und Razor-Dateien.
`docs/` enthält die kurzen Erklärungen, die SQL-Demo und die QR-Grafik.

## Sicherheit

Echte Zugangsdaten gehören ausschließlich in lokale User Secrets oder
Umgebungsvariablen. Testdaten verwenden und den QR-Code nach einem
Netzwerkwechsel lokal neu erzeugen.

