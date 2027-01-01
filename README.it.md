<p align="center"><img src="docs/logo.svg" width="72" alt=""></p>
<h1 align="center">FixLAN 2.0 · Beta 7</h1>
<p align="center"><strong>Diagnostica di rete e ottimizzazione guidata per Windows</strong></p>
<p align="center">
  <a href="https://wikilasagna.github.io/FixLAN/it.html">Sito ufficiale</a> ·
  <a href="https://github.com/wikilasagna/FixLAN/releases/tag/v2.0.0-beta.7">Download</a> ·
  <a href="README.md">English</a> ·
  <a href="PRIVACY.it.md">Privacy</a> ·
  <a href="SECURITY.md">Sicurezza</a>
</p>

**Linux** · [Alpha 2 per x64 e ARM64](https://github.com/wikilasagna/FixLAN/releases/tag/linux-v2.0.0-alpha.2) · Diagnostica, speed test e modifiche temporanee facoltative all’MTU. Ripristina prima di uscire. [Istruzioni e privacy](linux/README.md).

Misura la connessione prima e dopo ogni modifica. Scegli i parametri della scheda oppure valuta i suggerimenti automatici. FixLAN parte offline e ti lascia scegliere quali servizi abilitare a ogni avvio.

**Windows** · [x64](https://github.com/wikilasagna/FixLAN/releases/download/v2.0.0-beta.7/FixLAN-2.0.0-beta.7-win-x64.zip) · [ARM64 sperimentale](https://github.com/wikilasagna/FixLAN/releases/download/v2.0.0-beta.7/FixLAN-2.0.0-beta.7-win-arm64.zip) · [x86](https://github.com/wikilasagna/FixLAN/releases/download/v2.0.0-beta.7/FixLAN-2.0.0-beta.7-win-x86.zip) · [SHA-256](https://github.com/wikilasagna/FixLAN/releases/tag/v2.0.0-beta.7)

> Beta senza firma Windows. Verifica gli hash e conserva i backup. Le modifiche possono interrompere la connessione.

| Panoramica | Prima e dopo | Lab |
| :---: | :---: | :---: |
| [![Traffico](docs/overview.png)](docs/overview.png) | [![Velocità](docs/compare.png)](docs/compare.png) | [![Lab](docs/lab.png)](docs/lab.png) |

*Dati dimostrativi. Seleziona una schermata per ingrandirla. I miglioramenti non sono garantiti.*

## Lingue

Italiano · English · Français · Deutsch · Español · Português · 简体中文 · 日本語 · 한국어

In Profilo scegli lingua e paese separatamente. I messaggi di Windows e dei driver possono seguire le impostazioni del sistema. Il cinese usa i caratteri semplificati.

## Privacy nella Beta 7
Ogni avvio è in modalità locale. In Profilo autorizza solo i servizi necessari per la sessione. Il monitoraggio TCP richiede un permesso separato. Rimetti la spunta per revocare subito il consenso. Il primo avvio normale cifra i dati riconosciuti della Beta 3 sul posto con Windows DPAPI. Evita di riaprire la Beta 3 perché non può leggere i dati cifrati. Prima di eliminare i dati ripristina le eventuali modifiche di rete che vuoi annullare.

La Beta 7 maschera gli IPv4 locali, il gateway e i DNS nelle viste principali. In Profilo puoi disattivare la cronologia per i nuovi test. Le vecchie misure restano sul disco e i backup di ripristino rimangono cifrati. I confronti che richiedono un riavvio necessitano della cronologia.

## Diagnosi e ottimizzazione

In Panoramica trovi il punteggio e la verifica di stabilità. Il test mostra le velocità di trasferimento. La curva di upload indica i dati scritti nel flusso HTTP. Un aumento di almeno 50 ms della latenza TCP sotto carico suggerisce un possibile bufferbloat. Un trattino indica campioni insufficienti. Il test da solo non identifica con certezza la causa.

Scegli Gaming, Streaming o Lavoro in Ottimizza. In modalità automatica FixLAN si ferma se la velocità del collegamento è sotto il contratto, le sonde falliscono o il test iniziale indica possibili code. Il ripristino facoltativo aggiunge due prove sullo stesso server in caso di peggioramento. Se la mediana conferma un calo di oltre il 15% in download o upload, oppure una latenza superiore al 130% del valore iniziale più 10 ms, FixLAN richiede la conferma di amministratore per ripristinare i parametri. Servono backup e valori compatibili. DNS esclusi. La prova A/B mantiene regole proprie. Se il test si interrompe può servire il ripristino manuale.

## Aggiornamenti

In Profilo puoi attivare il controllo GitHub quando abiliti Internet oppure effettuare una ricerca manuale. Sono incluse le pre-release. Scegli un nome ZIP libero. Dopo la verifica di firma e hash, estrai e avvia manualmente. Gli eseguibili non hanno firma Authenticode.

## Primo avvio
1. In Impostazioni → Sistema → Informazioni controlla il tipo di sistema. Scegli x64 per la maggior parte dei PC Intel e AMD, arm64 per Windows su ARM (sperimentale) oppure x86 per Windows a 32 bit.
2. Verifica lo ZIP con Get-FileHash in PowerShell e confronta il risultato con SHA256SUMS.txt. Gli eseguibili sono privi di firma digitale. Estrai i file e avvia FixLAN.exe come utente standard. Il runtime .NET è incluso.
3. Controlla la scheda selezionata e annota i valori originali. Inizia con la sola analisi. I test online consumano traffico. Verifica ogni richiesta di amministratore e conserva i backup. Le modifiche possono interrompere la connessione. Evita sessioni remote e PC aziendali gestiti.

Per compilare consulta [README](README.md). Licenza GPL-3.0-only, senza garanzia.

[Privacy](PRIVACY.it.md) · [Regole di firma](CODE_SIGNING_POLICY.md) · [Rimozione](UNINSTALL.md)

## Feedback

Segnala un problema indicando versione di Windows, architettura e passaggi per riprodurlo. Oscura IP, nomi delle reti e dati personali. [GitHub Issues](https://github.com/wikilasagna/FixLAN/issues) · [GPL-3.0](LICENSE)
