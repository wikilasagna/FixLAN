# FixLAN 2.0 Beta 7 · Privacidade e dados locais

Ler este aviso não autoriza ligações. O FixLAN inicia offline. Selecione os serviços no perfil e guarde. Desmarque para revogar imediatamente. As permissões expiram ao fechar. O modo local interrompe a monitorização e as novas ligações online do FixLAN. Não controla o tráfego do sistema nem de outras aplicações. O histórico não é enviado ao programador.

Há permissões separadas para TCP da Cloudflare (1.1.1.1:443), LibreSpeed e servidores candidatos, servidor HTTPS próprio, IPinfo, cada serviço DNS (Cloudflare, Google e Quad9 para example.com) e GitHub. A pesquisa pode contactar vários servidores. Os operadores podem registar IP, pedidos e horários. Consulte as respetivas políticas. O tráfego varia, com cerca de 20 MiB por teste e 120 MiB por comparação repetida. Alterar o DNS do sistema afeta outras aplicações.

A procura automática de atualizações está inicialmente desativada. A verificação requer autorização e utiliza a ligação do sistema, que pode diferir do adaptador escolhido. O GitHub e os servidores de transferência recebem o IP de origem e o agente de utilizador do FixLAN. Os ZIP ficam fora da pasta de dados.

No arranque normal, os ficheiros reconhecidos da Beta 3 são cifrados no local e deixam de ser legíveis pelas versões anteriores. Definições, histórico (até 500 registos), comparações e cópias são cifrados com Windows DPAPI CurrentUser em %LOCALAPPDATA%\FixLAN\2.0-beta. Proteja a conta do Windows. Processos da mesma conta podem decifrar os dados. Os nomes podem revelar identificadores do adaptador, tipos e datas.

Os novos registos omitem o operador. Sem histórico, os registos anteriores ficam ocultos e as novas medições e comparações ficam apenas na memória. Alterações que exigem reinício ficam indisponíveis. Preferências, servidores próprios e cópias cifradas continuam a ser gravados. Os ficheiros anteriores permanecem.

A eliminação confirmada no perfil remove os ficheiros reconhecidos, incluindo as cópias de restauro, e fecha o FixLAN. Restaure primeiro as definições necessárias. As alterações de rede mantêm-se. Não há eliminação segura do disco nem remoção de cópias externas ou registos de terceiros. Capturas e registos da linha de comandos ficam separados e podem não estar cifrados.

Ocultar IPv4 local, gateway e DNS não anonimiza o tráfego. Verifique textos, etiquetas, janelas do sistema e do administrador e impressões. Remova os dados privados antes de publicar diagnósticos, ficheiros ou capturas.

Políticas dos fornecedores

Cloudflare — https://www.cloudflare.com/privacypolicy/
Google Public DNS — https://developers.google.com/speed/public-dns/privacy
Quad9 — https://quad9.net/privacy/policy/
IPinfo — https://ipinfo.io/privacy-policy
IPinfo — https://support.ipinfo.io/hc/en-us/articles/30792536251026-Data-Privacy
LibreSpeed — https://librespeed.org/ (Privacy Policy)
GitHub — https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement
