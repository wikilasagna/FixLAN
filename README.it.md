# FixLAN 2.0 · Beta 3

Analizza la scheda di rete, scegli i parametri manualmente o valuta i suggerimenti automatici. Confronta le misure prima e dopo e consulta Lab. Paese e lingua si impostano separatamente. La velocità può oscillare anche senza modifiche.

## Primo avvio
1. In Impostazioni → Sistema → Informazioni controlla il tipo di sistema. Scegli x64 per la maggior parte dei PC Intel e AMD, arm64 per Windows su ARM (sperimentale) oppure x86 per Windows a 32 bit.
2. Verifica lo ZIP con Get-FileHash in PowerShell e confronta il risultato con SHA256SUMS.txt. Gli eseguibili sono privi di firma digitale. Estrai i file e avvia FixLAN.exe come utente standard. Il runtime .NET è incluso.
3. Controlla la scheda selezionata e annota i valori originali. Inizia con la sola analisi. I test online consumano traffico. Verifica ogni richiesta di amministratore e conserva i backup. Le modifiche possono interrompere la connessione. Evita sessioni remote e PC aziendali gestiti.

Per compilare consulta [README](README.md). Licenza GPL-3.0-only, senza garanzia.
