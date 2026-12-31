# FixLAN 2.0 Beta 7 · 개인정보 및 로컬 데이터

이 문서를 읽어도 네트워크 권한이 부여되지 않습니다. 항상 오프라인으로 시작합니다. 프로필에서 서비스를 개별 선택하고 저장하세요. 선택을 해제하면 즉시 권한이 취소되며 종료 시 모든 권한이 만료됩니다. 로컬 전용 모드는 모니터링과 새 온라인 연결을 중지합니다. 운영체제와 다른 앱의 통신은 제어하지 않습니다. FixLAN은 개발자에게 기록을 보내지 않습니다.

Cloudflare TCP 측정(1.1.1.1:443), LibreSpeed 및 후보 서버, 사용자 지정 HTTPS 서버, IPinfo 조회, Cloudflare·Google·Quad9 각각의 DNS 비교(example.com), GitHub를 별도로 허용합니다. 서버 검색 중 여러 호스트에 연결할 수 있습니다. 각 운영자는 IP, 요청 및 시간을 기록할 수 있으므로 해당 정책을 확인하세요. 테스트당 약 20 MiB, 반복 비교는 약 120 MiB이며 실제 사용량은 다릅니다. 시스템 DNS 변경은 다른 앱에도 영향을 줍니다.

자동 업데이트 확인은 기본적으로 꺼져 있습니다. 확인에는 온라인 권한이 필요합니다. 시스템 연결을 사용하므로 테스트 어댑터와 다를 수 있습니다. GitHub와 다운로드 호스트에 원본 IP 및 FixLAN 사용자 에이전트가 전달됩니다. ZIP은 데이터 폴더 외부에 저장됩니다.

일반 시작 시 인식된 Beta 3 파일을 원래 위치에서 암호화하며 이전 버전은 읽을 수 없습니다. 설정, 기록(최대 500건), 비교 및 백업은 %LOCALAPPDATA%\FixLAN\2.0-beta 에 Windows DPAPI CurrentUser로 암호화해 저장합니다. 같은 사용자로 실행되는 프로세스는 복호화할 수 있습니다. Windows 계정을 보호하세요. 파일 이름에 어댑터 식별자, 종류 및 시간이 드러날 수 있습니다.

새 기록에는 통신사를 포함하지 않습니다. 기록을 끄면 기존 기록을 숨기고 새 측정 및 비교 결과를 메모리에만 보관합니다. 재부팅이 필요한 변경은 사용할 수 없습니다. 설정, 사용자 지정 서버 및 암호화된 백업은 계속 저장되며 기존 파일은 남습니다.

프로필에서 삭제를 확인하면 복원 백업을 포함한 인식된 파일을 삭제하고 종료합니다. 필요한 설정을 먼저 복원하세요. 삭제해도 네트워크 변경은 유지되며 디스크 완전 삭제, 외부 백업 및 타사 로그 삭제는 수행하지 않습니다. 명령줄에서 생성한 화면과 로그는 별도 파일로 암호화되지 않을 수 있습니다.

로컬 IPv4, 게이트웨이 및 DNS를 가려도 통신이 익명화되지는 않습니다. 공유 전 입력값, 레이블, 시스템 및 관리자 창과 인쇄 내용을 확인하세요. 민감한 정보를 지우지 않은 진단 자료, 파일 및 스크린샷을 공개하지 마세요.

서비스별 정책

Cloudflare — https://www.cloudflare.com/privacypolicy/
Google Public DNS — https://developers.google.com/speed/public-dns/privacy
Quad9 — https://quad9.net/privacy/policy/
IPinfo — https://ipinfo.io/privacy-policy
IPinfo — https://support.ipinfo.io/hc/en-us/articles/30792536251026-Data-Privacy
LibreSpeed — https://librespeed.org/ (Privacy Policy)
GitHub — https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement
