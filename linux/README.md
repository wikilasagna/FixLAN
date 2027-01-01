# FixLAN per Linux · Alpha 1

Build sperimentale indipendente dalla versione Windows. Per desktop Linux con glibc, X11 o XWayland, librerie desktop X11, fontconfig, ICU, OpenSSL e font per la lingua scelta. Il runtime .NET 10 è incluso nei pacchetti binari. Collaudo preliminare su Debian 12 emulato con Xvfb. Le prestazioni su hardware fisico e Wayland restano da verificare. Non usare sudo.

## Avvio

Estrai l'archivio della tua architettura, entra nella cartella estratta ed esegui `./FixLAN`. Se il gestore archivi ha perso i permessi, esegui `chmod u+x FixLAN`. Per avviare senza animazioni usa `FIXLAN_REDUCED_MOTION=1 ./FixLAN`.

## Dati e limiti

- Panoramica legge i contatori delle interfacce IPv4 attive. Il collegamento locale indica la velocità negoziata, non la banda Internet. La modalità automatica cerca la route predefinita con metrica minore in /proc/net/route, poi la prima interfaccia disponibile. Verifica la scelta su VPN, bridge e sistemi con routing avanzato.
- I test partono solo su richiesta. Lab apre cinque connessioni TCP a 1.1.1.1:443 (Cloudflare). Il test di velocità usa un server LibreSpeed a scelta (GARR Roma o Clouvider Francoforte), circa 16 MiB in download e 4 MiB casuali in upload. HTTPS indica il tempo di risposta a una richiesta, comprensivo di elaborazione. Le misure includono overhead e possono essere limitate dal server. Il limite complessivo è 45 secondi.
- I test vincolano il socket all'IPv4 locale selezionato. Usano il DNS di sistema e connessioni dirette senza proxy HTTP. La route effettiva dipende da Linux. Non avviare test se devi usare un proxy obbligatorio. Il destinatario vede l'IP pubblico. Nessuna telemetria, cronologia persistente o modifica alla configurazione. Lingua e animazioni valgono per la sessione.
- Nessuna ottimizzazione attiva, modifica DNS, ripristino o aggiornamento automatico. I pacchetti non sono firmati. Verifica gli hash SHA-256 prima di avviare questa versione di prova.

## Se il test non parte

Verifica che la scheda scelta sia connessa e abbia un IPv4. Se manca il DNS, controlla prima che il sito del server sia raggiungibile. In caso di timeout puoi riprovare con l'altro server. Se la verifica TLS fallisce, controlla l'orologio e i certificati di sistema. Non disattivare la verifica. Un test annullato o incompleto non produce risultati.

## Sviluppo

Dalla radice dei sorgenti, con SDK .NET 10:

    dotnet run --project linux/tests
    dotnet publish linux/FixLAN.Linux.csproj -c Release -r linux-x64 --self-contained true
    dotnet publish linux/FixLAN.Linux.csproj -c Release -r linux-arm64 --self-contained true

Il test fuori schermo genera immagini con una scheda e traffico simulati in artifacts. L'app usa dati locali reali. Su Linux verificare apertura, lingua, movimento, cambio interfaccia, perdita della connessione, annullamento dei test e chiusura. Non pubblicare dati di rete personali.

FixLAN GPL-3.0. Logo dal progetto Windows, traduzioni derivate dalla tabella originale. Interfaccia Avalonia 11.3.24, font Inter, rendering SkiaSharp e HarfBuzzSharp. Le licenze dei componenti sono in linux/notices nei sorgenti e nei file di testo inclusi nei binari.
