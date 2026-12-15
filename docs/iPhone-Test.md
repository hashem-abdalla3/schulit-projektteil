# iPhone-Test im WLAN

1. Laptop und iPhone mit demselben WLAN verbinden.
2. Anwendung am Laptop starten.
3. Am Laptop `/qr?raum=D1.01` öffnen und den QR-Code anzeigen.
4. QR-Code mit dem iPhone scannen.
5. Testmeldung absenden und danach im Admin-Dashboard prüfen.

`localhost` funktioniert nur auf dem Laptop selbst. Der QR-Code muss deshalb
die aktuelle lokale WLAN-Adresse des Laptops enthalten. Diese Adresse kann sich
bei einem Netzwerkwechsel ändern.

