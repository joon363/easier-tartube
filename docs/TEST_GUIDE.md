# Test Verification Report & Manual Test Cases

이 문서는 CI/CD 파이프라인에 포함하지 않고, 사용자와 개발자가 직접 **Easier Tartube**의 핵심 기능(단일 영상 / 플레이리스트, MP3 / MP4 변환)을 수동 및 CLI로 검증할 수 있도록 작성된 테스트 가이드입니다.

---

## 1. 테스트 대상 URL

1. **플레이리스트 테스트 URL (MP3 & MP4)**
   - URL: `https://youtube.com/playlist?list=PLHPqP-BRgE_Y&si=eDsW-U5b8zuL3P-5`
   - 목적: 플레이리스트 전체 일괄 다운로드 및 플레이리스트 전용 폴더 분류, MP3 추출 및 MP4(H.264/AAC) 병합 검증.

2. **단일 영상 테스트 URL (MP3 & MP4)**
   - URL: `https://www.youtube.com/watch?v=UM9XNpgrqVk`
   - 목적: 1080p 고화질 H.264 비디오 + AAC 오디오 다운로드 및 MP3 고음질 오디오 추출 검증.

---

## 2. 수동 GUI 테스트 절차

### 2.1 단일 영상 테스트 (`UM9XNpgrqVk`)
1. `EasierTartube.exe`를 실행합니다.
2. 첫 번째 URL 입력란에 `https://www.youtube.com/watch?v=UM9XNpgrqVk`를 입력합니다.
3. 포맷을 `1080p (MP4 - Premiere/H.264)` 또는 `Best Quality (Default / H.264 MP4)`로 선택합니다.
4. **+** 버튼을 눌러 새 행을 추가하고, 동일한 URL을 입력한 후 포맷을 `Audio Only (MP3)`로 선택합니다.
5. 저장 폴더를 선택(또는 기본 폴더 유지)하고 **"Start Download"** 버튼을 클릭합니다.
6. **검증 기준**:
   - 두 행 모두 진행률 표시줄이 100%에 도달하고 상태가 `Completed`로 표시되어야 함.
   - 저장 폴더에 `.mp4` 비디오 파일과 `.mp3` 오디오 파일이 정상 생성되어야 함.
   - Adobe Premiere Pro 등에 해당 `.mp4` 파일을 드래그했을 때 비디오/오디오 스트림이 정상 로드되어야 함.

### 2.2 플레이리스트 테스트 (`PLHPqP-BRgE_Y`)
1. URL 입력란에 `https://youtube.com/playlist?list=PLHPqP-BRgE_Y`를 입력합니다.
2. 포맷을 `Best Quality (Default / H.264 MP4)` 또는 `Audio Only (MP3)`로 지정합니다.
3. **"Start Download"**를 누릅니다.
4. **검증 기준**:
   - 저장 폴더 내에 `[플레이리스트 이름]` 폴더가 생성되고, 그 안에 `01 - 영상제목.mp4` 또는 `.mp3` 파일들이 순서대로 다운로드되어야 함.
   - 이미 다운로드 완료된 상태에서 다시 Start를 눌렀을 때, 다운로드를 중복하지 않고 바로 건너뛰기(Skip)되어야 함.

---

## 3. CLI 스크립트 검증 명령 (PowerShell)

UI 없이 백엔드 엔진 및 번들 바이너리 작동을 확인하려면 아래 명령을 실행합니다:

```powershell
$binDir = ".\bin"
$outputDir = ".\test_downloads"

# 1. 단일 영상 MP4 (H.264 / AAC)
& "$binDir\yt-dlp.exe" --ffmpeg-location "$binDir" -f "bv*[vcodec^=avc1][height<=1080]+ba*[acodec^=mp4a]/bv*[height<=1080]+ba/b[height<=1080]/best" --recode-video mp4 -o "$outputDir\%(title)s [%(id)s].%(ext)s" "https://www.youtube.com/watch?v=UM9XNpgrqVk"

# 2. 단일 영상 MP3 추출
& "$binDir\yt-dlp.exe" --ffmpeg-location "$binDir" -x --audio-format mp3 --audio-quality 0 -o "$outputDir\%(title)s [%(id)s].%(ext)s" "https://www.youtube.com/watch?v=UM9XNpgrqVk"

# 3. 플레이리스트 MP4 일괄 다운로드
& "$binDir\yt-dlp.exe" --ffmpeg-location "$binDir" --yes-playlist -f "bv*[vcodec^=avc1]+ba*[acodec^=mp4a]/bv*+ba/b" --recode-video mp4 -o "$outputDir\%(playlist_title,playlist)s\%(playlist_index&{:02d} - |)s%(title)s [%(id)s].%(ext)s" "https://youtube.com/playlist?list=PLHPqP-BRgE_Y"

# 4. 플레이리스트 MP3 일괄 추출
& "$binDir\yt-dlp.exe" --ffmpeg-location "$binDir" --yes-playlist -x --audio-format mp3 --audio-quality 0 -o "$outputDir\%(playlist_title,playlist)s\%(playlist_index&{:02d} - |)s%(title)s [%(id)s].%(ext)s" "https://youtube.com/playlist?list=PLHPqP-BRgE_Y"
```
