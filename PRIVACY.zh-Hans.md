# FixLAN 2.0 Beta 7 · 隐私与本地数据

阅读本说明并不会授权联网。每次启动均为离线模式。请在“配置”中分别选择服务并保存。取消勾选可立即撤销相应权限，退出时所有权限失效。仅本地模式会停止监控并阻止新的在线连接，但不控制系统和其他应用的流量。FixLAN 不向开发者发送您的历史记录。

可分别授权 Cloudflare TCP 探测（1.1.1.1:443）、LibreSpeed 和候选测速服务器、自定义 HTTPS 服务器、IPinfo 查询、Cloudflare、Google、Quad9 的 DNS 测试（example.com）以及 GitHub 更新。发现服务器时可能连接多个主机。对方可以看到并记录 IP、请求和时间，请查看各运营商的政策。单次测速约用 20 MiB，多次对比约用 120 MiB，实际流量可能不同。修改系统 DNS 也会影响其他应用。

自动更新检查默认关闭。检查需要在线授权，使用系统连接，可能不同于测速网卡。GitHub 和下载主机会收到源 IP 和 FixLAN 用户代理。下载的 ZIP 位于数据目录之外。

正常启动时会就地加密识别出的 Beta 3 文件，旧版无法再读取。设置、历史记录（最多 500 条）、对比和备份使用 Windows DPAPI CurrentUser 加密，路径为 %LOCALAPPDATA%\FixLAN\2.0-beta。同一用户下的进程可能解密。请保护 Windows 账户。文件名可能透露网卡标识、类型和时间。

新历史记录不含运营商。关闭历史记录时隐藏旧记录，新测量和对比结果仅留在内存中，无法使用需要重启的更改。设置、自定义服务器和加密备份仍写入磁盘。旧文件不会自动删除。

在配置中确认删除数据后，FixLAN 会删除识别出的文件（包括恢复备份）并关闭。请先还原需要撤销的设置。删除不会撤销网络更改、彻底擦除磁盘或删除外部备份和第三方日志。命令行生成的截图及日志可能未加密，需单独处理。

界面遮盖本地 IPv4、网关和 DNS，不会匿名化网络流量。分享前请检查自定义文本、标签、系统和管理员对话框及打印内容。请勿公开未脱敏的文件、截图和诊断结果。

服务商隐私政策

Cloudflare — https://www.cloudflare.com/privacypolicy/
Google Public DNS — https://developers.google.com/speed/public-dns/privacy
Quad9 — https://quad9.net/privacy/policy/
IPinfo — https://ipinfo.io/privacy-policy
IPinfo — https://support.ipinfo.io/hc/en-us/articles/30792536251026-Data-Privacy
LibreSpeed — https://librespeed.org/ (Privacy Policy)
GitHub — https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement
