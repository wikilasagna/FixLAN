# FixLAN 2.0 Beta 7 · Datenschutz und lokale Daten

Das Lesen erlaubt keinen Netzwerkzugriff. FixLAN startet offline. Dienste im Profil einzeln auswählen und speichern. Abwählen widerruft die Freigabe sofort. Alle Freigaben enden beim Schließen. Der lokale Modus stoppt die Überwachung und neue Onlineverbindungen von FixLAN. Systemverkehr und andere Apps bleiben unberührt. Der Entwickler erhält keinen Verlauf.

Getrennte Freigaben gelten für Cloudflare TCP (1.1.1.1:443), LibreSpeed und mögliche Testserver, einen eigenen HTTPS-Server, IPinfo, jeden DNS-Dienst (Cloudflare, Google, Quad9 für example.com) und GitHub. Die Suche kann mehrere Hosts kontaktieren. Betreiber können IP, Anfragen und Zeitpunkte protokollieren. Beachte ihre Richtlinien. Richtwerte sind 20 MiB pro Test und 120 MiB pro wiederholtem Vergleich. Änderungen am System-DNS betreffen auch andere Apps.

Automatische Updateprüfungen sind anfangs aus. Die Prüfung benötigt eine Freigabe und nutzt die Systemverbindung, eventuell einen anderen Adapter. GitHub und Downloadanbieter erhalten Quell-IP und FixLAN-User-Agent. ZIPs liegen außerhalb des Datenordners.

Beim normalen Start werden erkannte Beta-3-Dateien vor Ort verschlüsselt. Ältere Versionen können sie nicht mehr lesen. Einstellungen, Verlauf (maximal 500 Einträge), Vergleiche und Sicherungen liegen mit Windows DPAPI CurrentUser verschlüsselt unter %LOCALAPPDATA%\FixLAN\2.0-beta. Schütze dein Windows-Konto. Prozesse unter deinem Konto können die Daten entschlüsseln. Dateinamen können Adapterkennungen, Typen und Zeitstempel verraten.

Neue Einträge enthalten keinen Anbieter. Ohne Verlauf bleiben alte Einträge verborgen und neue Messungen und Vergleiche nur im Arbeitsspeicher. Änderungen mit Neustart sind gesperrt. Einstellungen, eigene Server und verschlüsselte Sicherungen werden weiter gespeichert. Vorhandene Dateien bleiben erhalten.

Bestätigtes Löschen im Profil entfernt erkannte Dateien einschließlich Sicherungen und beendet FixLAN. Stelle Einstellungen vorher wieder her. Netzwerkänderungen bleiben bestehen. Keine sichere Datenträgerlöschung, keine Entfernung externer Kopien oder fremder Protokolle. Bilder und Prüfprotokolle der Befehlszeile liegen separat und sind eventuell unverschlüsselt.

Das Ausblenden lokaler IPv4-, Gateway- und DNS-Adressen anonymisiert den Verkehr nicht. Prüfe eigene Texte, Beschriftungen, System- und Administratorfenster sowie Ausdrucke. Veröffentliche Dateien, Diagnosen und Bilder nur nach Entfernung privater Daten.

Datenschutz der Anbieter

Cloudflare — https://www.cloudflare.com/privacypolicy/
Google Public DNS — https://developers.google.com/speed/public-dns/privacy
Quad9 — https://quad9.net/privacy/policy/
IPinfo — https://ipinfo.io/privacy-policy
IPinfo — https://support.ipinfo.io/hc/en-us/articles/30792536251026-Data-Privacy
LibreSpeed — https://librespeed.org/ (Privacy Policy)
GitHub — https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement
