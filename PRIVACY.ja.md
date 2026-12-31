# FixLAN 2.0 Beta 7 · プライバシーとローカルデータ

この文書を読んでも通信は許可されません。毎回オフラインで起動します。プロファイルでサービスごとに選択して保存してください。チェックを外すと直ちに許可が取り消され、終了時には全ての許可が失効します。ローカルのみに戻すと監視と新規のオンライン接続が止まります。OS や他のアプリの通信は対象外です。履歴を開発者に送信することはありません。

Cloudflare の TCP 測定（1.1.1.1:443）、LibreSpeed と候補サーバー、独自の HTTPS サーバー、IPinfo、Cloudflare・Google・Quad9 の各 DNS 比較（example.com）、GitHub は個別に許可します。検索時には複数のホストに接続することがあります。相手は IP、要求、時刻を記録できます。各運営者の方針をご確認ください。通信量の目安は1回約20 MiB、反復比較は約120 MiBです。システム DNS の変更は他のアプリにも影響します。

更新の自動確認は初期状態では無効です。確認には通信許可が必要です。システムの接続を使うため、測定用アダプターと異なる場合があります。GitHub と配信元に送信元 IP と FixLAN のユーザーエージェントが伝わります。ZIP はデータフォルダーの外に保存されます。

通常起動時に認識した Beta 3 ファイルをその場で暗号化します。旧版では読めません。設定、履歴（最大500件）、比較、復元用バックアップは %LOCALAPPDATA%\FixLAN\2.0-beta に Windows DPAPI CurrentUser で暗号化して保存します。同じユーザーのプロセスは復号できる場合があります。Windows アカウントを保護してください。ファイル名からアダプター識別子、種類、時刻が分かる場合があります。

新しい履歴には事業者名を保存しません。履歴を無効にすると過去の履歴を隠し、新しい測定と比較はメモリ内に限ります。再起動を伴う変更は使えません。設定、独自の接続先、暗号化したバックアップは引き続き保存され、既存ファイルは残ります。

プロファイルで削除を確認すると、復元用バックアップを含む認識済みのファイルを削除して終了します。必要な復元は先に行ってください。ネットワーク変更の取り消し、ディスクの完全消去、外部バックアップや第三者ログの削除は行いません。コマンドラインの画像やログは別扱いで暗号化されない場合があります。

画面のローカル IPv4、ゲートウェイ、DNS を隠しても通信は匿名になりません。共有前に入力内容、ラベル、システムや管理者の画面、印刷内容を確認し、診断結果や画像、ファイルは個人情報を除いてから公開してください。

各サービスの方針

Cloudflare — https://www.cloudflare.com/privacypolicy/
Google Public DNS — https://developers.google.com/speed/public-dns/privacy
Quad9 — https://quad9.net/privacy/policy/
IPinfo — https://ipinfo.io/privacy-policy
IPinfo — https://support.ipinfo.io/hc/en-us/articles/30792536251026-Data-Privacy
LibreSpeed — https://librespeed.org/ (Privacy Policy)
GitHub — https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement
