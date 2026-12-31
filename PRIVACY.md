# Privacy

Every launch starts in local mode. Enable online tools explicitly in Profile for the current session. Rechecking Local only stops monitoring and revokes permission for new connections. Operating system traffic, including DNS from other applications, is outside this control.

On normal startup FixLAN encrypts recognized Beta 3 files in place. Settings, history (up to 500 records), comparisons and backups use Windows DPAPI CurrentUser in %LOCALAPPDATA%\FixLAN\2.0-beta. Keep your Windows account and profile secure. Processes running as you may decrypt these files. Filenames can reveal adapter identifiers, file types and timestamps. Older versions cannot read migrated files.

Profile → Delete FixLAN data removes recognized local files including rollback backups after confirmation and closes FixLAN. Restore settings first if necessary. Deletion does not undo network changes, securely overwrite disk sectors, erase external backups or remove third-party logs. Diagnostic command-line output such as demo screenshots and check logs is separate and may be unencrypted. Review it before sharing.

Online features can contact 1.1.1.1 on TCP 443, IPinfo for optional lookup, LibreSpeed and candidate test servers or a configured endpoint. DNS comparisons can query public resolvers including Cloudflare, Google and Quad9 for example.com. Providers see the requesting IP and may log requests. Server discovery can contact several hosts. Budget roughly 20 MiB per test and 120 MiB for repeated comparisons, with actual traffic varying. Use local mode to restrict online features. Changing system DNS affects other applications too.

Never attach unredacted diagnostics, local files or screenshots containing real network details to public issues.
