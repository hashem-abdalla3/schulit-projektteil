# Projektstruktur (kurz)

```text
Browser / iPhone
       |
       v
ReportsController  ->  AppDbContext  ->  SQLite (schulit.db)
       |
       +--> Meldeformular und QR-Code

AdminController  ->  Login, Dashboard und Statusänderung
```

Die Anwendung ist lokal auf dem Laptop gestartet. Das Handy greift nur über
die WLAN-Adresse des Laptops zu.

