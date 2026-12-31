# Privacy

Settings, history (up to 500 records), comparisons and backups can persist in %LOCALAPPDATA%\FixLAN\2.0-beta without application-level encryption. Backups may identify adapters. Close FixLAN and remove that folder to erase local state after preserving any backups needed for recovery.

Online features can contact 1.1.1.1 on TCP 443, IPinfo for optional lookup, LibreSpeed and candidate test servers or a configured endpoint. DNS comparisons can query public resolvers including Cloudflare, Google and Quad9 for example.com. Providers see the requesting IP and may log requests. Server discovery can contact several hosts. Budget roughly 20 MiB per test and 120 MiB for repeated comparisons, with actual traffic varying. Use local mode to restrict online features. Changing system DNS affects other applications too.

Never attach unredacted diagnostics, local files or screenshots containing real network details to public issues.
