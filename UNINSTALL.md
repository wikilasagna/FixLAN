# Removing FixLAN

1. While you still have the backups, restore any adapter and DNS settings you want to undo. Use the same Windows account and adapter. Verify the result in Windows. If restoration fails, keep the backups and recover the original settings manually before continuing.
2. Close FixLAN and remove the extracted application folder and any downloaded ZIPs. No installer is needed. Deleting the application does not undo network changes.
3. To discard settings, history and recovery data, remove only %LOCALAPPDATA%\FixLAN\2.0-beta after checking that no other beta still needs it. Delete exported reports separately. Ordinary deletion does not guarantee forensic erasure.

## Rimozione

Prima di eliminare i backup ripristina le impostazioni della scheda e dei DNS che vuoi annullare, con lo stesso account e la stessa scheda. Verifica in Windows. Se il ripristino fallisce conserva i backup e ripristina manualmente i valori originali. Chiudi FixLAN, elimina la cartella estratta e gli ZIP scaricati. La rimozione lascia in vigore le modifiche alla rete.

Per eliminare preferenze, cronologia e backup, rimuovi solo %LOCALAPPDATA%\FixLAN\2.0-beta dopo aver verificato che non serva ad altre beta. Elimina separatamente i report esportati. La cancellazione ordinaria non garantisce la rimozione forense.
