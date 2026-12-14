# Act of Aggression 한글 패치 런처

Steam판 Act of Aggression(Reboot Edition 포함)의 영어 텍스트를 한국어로 바꾸는 런처입니다.

## 사용법

1. [`dist/AoA-Korean-Launcher.exe`](dist/AoA-Korean-Launcher.exe)를 실행합니다. 게임 폴더는 자동으로 찾습니다.
2. **한글 패치 적용**을 누릅니다.
3. **게임 실행**을 누릅니다. 게임 언어는 English로 둡니다.

되돌리려면 **원본 복원**을 누릅니다. Steam 업데이트나 무결성 검사 뒤에는 패치를 다시 적용하세요.

## 동작 방식

- 게임의 `ZZ_Win.dat` 파일에 있는 영어 텍스트 표만 바꿉니다. 실행 파일과 폰트는 건드리지 않습니다.
- 바꾸기 전 원본을 게임 폴더의 `_KoreanPatchBackup`에 저장합니다.
- 한글 글꼴과 일부 번역은 게임에 이미 들어 있는 미완성 한국어 데이터를 사용합니다.

## 개발

| 경로 | 내용 |
| --- | --- |
| `launcher/` | 런처와 패치 코드 (C#, .NET Framework 4) |
| `translation/ko.tsv` | 번역. 영어 원문의 해시와 한국어 문장 |
| `tools/` | 텍스트 추출, 병합, 검증 스크립트 (Python) |
| `build.cmd` | 빌드. Windows에 들어 있는 컴파일러를 사용 |

영어 원문 등 게임 데이터는 저장소에 올리지 않습니다.
