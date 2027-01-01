# FixLAN per Linux · Alpha 2

Build sperimentale indipendente dalla versione Windows. Per desktop Linux con glibc, X11 o XWayland, librerie desktop X11, fontconfig, ICU, OpenSSL e font per la lingua scelta. Il runtime .NET 10 è incluso nei pacchetti binari. Test desktop Ubuntu 24.04 x64 e ARM64 con Xvfb. La verifica su hardware fisico e Wayland nativo resta aperta. Avvia come utente normale, senza sudo.

## Avvio

Estrai l'archivio della tua architettura, entra nella cartella estratta ed esegui `./FixLAN`. Se il gestore archivi ha perso i permessi, esegui `chmod u+x FixLAN`. Per avviare senza animazioni usa `FIXLAN_REDUCED_MOTION=1 ./FixLAN`.

## Dati e limiti

- Panoramica legge i contatori delle interfacce IPv4 attive. Il collegamento locale indica la velocità negoziata, non la banda Internet. La modalità automatica cerca la route predefinita con metrica minore in /proc/net/route, poi la prima interfaccia disponibile. Verifica la scelta su VPN, bridge e sistemi con routing avanzato.
- I test partono solo su richiesta. Il server automatico confronta la mediana di tre richieste HTTPS dopo un riscaldamento a GARR (Roma) e Clouvider (Francoforte). Il test singolo usa circa 16 MiB in download e 4 MiB casuali in upload. Il grafico mostra medie progressive e scritture sullo stream, la misura finale include la risposta del server.
- Le connessioni usano l’IPv4 selezionato, il DNS di sistema e collegamenti diretti senza proxy HTTP. La route dipende da Linux. Non avviare test se devi usare un proxy obbligatorio. I destinatari vedono l’IP pubblico. Nessuna telemetria. Cronologia facoltativa di 20 risultati in RAM fino alla chiusura, senza IP o identificativi. Tema, animazioni e lingua valgono per la sessione.
- Lab esegue 20 prove TCP verso 1.1.1.1 porta 443, 10 ping ICMP allo stesso indirizzo e risoluzione di GARR, eventualmente dalla cache. La qualità indicativa parte da 100 e sottrae 5 per ogni tentativo TCP fallito, jitter medio in ms e un quinto della latenza media. ICMP può essere filtrato. Il test bufferbloat separato stima la differenza di latenza TCP sotto carico rispetto al riposo con almeno tre campioni per fase. Il risultato dipende anche dal percorso verso Cloudflare.
- La lettura del segnale Wi-Fi dipende dal driver e da /proc/net/wireless. Per ICMP serve /usr/bin/ping di iputils. I valori mancanti non indicano velocità o perdita zero.

## Ottimizza

Analizza il DNS di sistema e invia ping IPv4 a 1.1.1.1 senza frammentazione. La proposta automatica di riduzione dell’MTU richiede risposte positive a pacchetti piccoli e ripetuti insuccessi alla dimensione attuale. È una stima su un singolo percorso. Filtri, tunnel o errori ICMP possono renderla inconcludente. Selezione manuale fra valori predefiniti da 1280 a 1500, solo in riduzione. Nessun cambio DNS.

Applica MTU avvia il test iniziale, richiede autorizzazione tramite pkexec per un singolo comando ip link set e ripete il test sullo stesso server (circa 40 MiB complessivi). Percentuali positive indicano più velocità o meno latenza. Nessuna garanzia di miglioramento. Sono necessari interfaccia fisica compatibile, /usr/sbin/ip, /usr/bin/pkexec e un agente PolicyKit. Non usare durante sessioni remote o su reti amministrate. La modifica può interrompere la rete.

Ripristina MTU prima di uscire, anche se il secondo test fallisce. Serve una nuova autorizzazione. La copia del valore originale rimane solo in RAM. Il ripristino verifica nome, tipo, IPv4 e MTU e si ferma se trova valori inattesi. In caso di uscita forzata o ripristino non disponibile controlla il profilo nel gestore di rete e riconnetti la scheda. FixLAN non scrive nei profili persistenti. Pacchetti senza firma, verificare SHA-256.

## Se il test non parte

Verifica che la scheda scelta sia connessa e abbia un IPv4. Se manca il DNS, controlla prima che il sito del server sia raggiungibile. In caso di timeout puoi riprovare con l'altro server. Se la verifica TLS fallisce, controlla l'orologio e i certificati di sistema. Non disattivare la verifica. Un test annullato o incompleto non produce risultati.

## Sviluppo

Dalla radice dei sorgenti, con SDK .NET 10:

    dotnet run --project linux/tests
    dotnet publish linux/FixLAN.Linux.csproj -c Release -r linux-x64 --self-contained true
    dotnet publish linux/FixLAN.Linux.csproj -c Release -r linux-arm64 --self-contained true

Il test fuori schermo genera immagini con una scheda e traffico simulati in artifacts. L'app usa dati locali reali. Su Linux verificare apertura, lingua, movimento, cambio interfaccia, perdita della connessione, annullamento dei test e chiusura. Non pubblicare dati di rete personali.

FixLAN GPL-3.0. Logo dal progetto Windows, traduzioni derivate dalla tabella originale. Interfaccia Avalonia 11.3.24, font Inter, rendering SkiaSharp e HarfBuzzSharp. Le licenze dei componenti sono in linux/notices nei sorgenti e nei file di testo inclusi nei binari.
