# Handventure

**Game nhập vai 2D giúp người mới học ngôn ngữ ký hiệu Mỹ (ASL) bằng chính đôi tay, với AI chấm từng lần ký qua webcam.**

Đồ án tốt nghiệp, Khoa Công nghệ thông tin 1, Học viện Công nghệ Bưu chính Viễn thông (PTIT).

| Tài liệu | Link |
|---|---|
| 🎬 Video demo | https://drive.google.com/file/d/1m67VBGBOovNKjW7gUz0cRB6l-TPK8QMw/view?usp=drive_link |
| 📊 Slide thuyết trình | https://docs.google.com/presentation/d/11WsKeh2mXneFX0EOiUaN4YgZ1zII0RjL/edit?usp=drive_link&ouid=102182741663397073175&rtpof=true&sd=true |

| Vai trò | Họ tên |
|---|---|
| Sinh viên thực hiện | Phan Thanh Tân |
| Sinh viên thực hiện | Nguyễn Thị Như Quỳnh |
| Giảng viên hướng dẫn | Nguyễn Mạnh Sơn |

## Mục lục

1. [Giới thiệu](#1-giới-thiệu)
2. [Cấu trúc game](#2-cấu-trúc-game)
3. [Kiến trúc hệ thống](#3-kiến-trúc-hệ-thống)
4. [Cấu trúc thư mục](#4-cấu-trúc-thư-mục)
5. [Cài đặt và chạy](#5-cài-đặt-và-chạy)
6. [Điều khiển](#6-điều-khiển)
7. [Build và kiểm thử](#7-build-và-kiểm-thử)
8. [Nguồn dữ liệu và tài nguyên](#8-nguồn-dữ-liệu-và-tài-nguyên)

## 1. Giới thiệu

Người chơi vào vai **Pim**, hoàng tử út là người Điếc, ở vương quốc nơi phép thuật sinh ra từ ký hiệu tay. Đánh quái, mở rương, mở cửa hay trả lời nhân vật đều là một lần ký thật trước webcam.

- **Nhận diện 26 chữ cái và 100 từ ASL** bằng webcam thường, chạy trên CPU ngay tại máy.
- **Sign Score 0–100** cho mỗi lần ký; trong trận đánh, điểm quyết định sức đòn.
- **Ôn tập thích ứng:** ký hiệu còn yếu hoặc đến hạn tự quay lại trong trận đánh, Rương Ôn và Trạm Luyện Tập.
- **Gợi ý 3 mức** tăng dần khi ký sai, kèm video mẫu và mẹo phân biệt ký hiệu dễ nhầm.

| Thành phần | Công nghệ |
|---|---|
| Game | Unity 6 (6000.3.9f1), C#, URP, Input System, Cinemachine |
| Nhận diện | Python 3.10–3.12, MediaPipe 0.10.14, ONNX Runtime 1.30.0 |
| Kết nối | WebSocket nội bộ (`127.0.0.1`) |

## 2. Cấu trúc game

### 2.1 Vòng học

```mermaid
flowchart LR
    A[Học] --> B[Luyện] --> C[Dùng trong game] --> D[AI đánh giá] --> E[Phản hồi] --> F[Ôn lại]
    F --> C
```

| Bước | Trong game |
|---|---|
| Học | Xem video mẫu, đọc cách ký, ký đúng 3 lần thì ký hiệu vào Sổ Ký Hiệu |
| Luyện | Trạm Luyện Tập, 5 lần ký mỗi lượt, có phần kiểm tra ẩn gợi ý |
| Dùng | Đánh quái, mở rương, mở cửa rune, trả lời NPC |
| AI đánh giá | Sign Score: dưới 60 là chưa đạt, từ 90 là Perfect |
| Phản hồi | Nhận xét sau mỗi lần ký, gợi ý 3 mức |
| Ôn lại | Game tự chọn ký hiệu yếu hoặc đến hạn |

### 2.2 Bản đồ

| Chương | Vùng | Nội dung chính | Cấp đề nghị |
|---|---|---|---|
| 0 | Làng Khởi Đầu | Bà Vú, Trưởng làng, Bảng chữ, Trạm Luyện Tập, Đền Ghi Nhớ | 1 |
| 0 | Tiền sảnh Hầm Rễ Cây | Cửa rune chữ I, lối vào Hầm D1 | 1 |
| 0 | Đảo Nhỏ | Rương ẩn | 1 |
| 1 | Lâu Đài Bình Minh | Lễ Chọn Kế Vị, Pháp sư Lam, Học Viện | 2 |
| 1 | Bìa Làng | Goblin vây Bà Vú, goblin quay lại mỗi ngày | 2 |
| 1 | Hầm D1 (Hầm Rễ Cây) | Cửa rune chữ F, phòng phân biệt A/T, Ấn Đất | 4 |

### 2.3 Nhiệm vụ

| Mã | Nhiệm vụ | Ký hiệu mới |
|---|---|---|
| M01 | Buổi sáng ở làng | HELLO, YES |
| M02 | Không ai hiểu | NO |
| M03 | Bảng chữ và chiếc rương | B, C, OPEN, THANK-YOU, L |
| M04 | Tập ở Trạm | (ôn lại) |
| M05 | Goblin trộm bánh | PLEASE, I |
| M06 | Lời triệu về lâu đài | (ôn lại) |
| M07 | Ngôn Tay đầu tiên | O, F, H, P |
| M09 | Goblin vây Bà Vú | (ôn lại) |
| M10 | Thử thách thứ nhất | A, T (và E, N khi đánh Bọ rễ) |

M08 nằm ngoài phạm vi đồ án, nên M07 nối thẳng sang M09.

### 2.4 Các hệ thống

| Hệ thống | Vai trò |
|---|---|
| Trận đánh | Mỗi đòn là một ký hiệu. Không có trạng thái thua |
| Rương | Rương Tập Sự, Rương Chữ, Rương Ôn, rương ẩn, rương Ấn Đất. Mỗi khoá là một lần ký đúng |
| Hội thoại | Người chơi trả lời NPC bằng thẻ ký hiệu |
| Học Viện | Học chữ cái mới theo bài |
| Trạm Luyện Tập | Luyện và tự kiểm tra |
| Sổ Ký Hiệu | Tra cứu, huy chương Đồng → Bạc → Vàng → Kim cương, tab Cần ôn |
| Đền Ghi Nhớ | Lưu tiến trình |
| Tiến trình | EXP, cấp độ, coin, cảnh báo khi vào hầm vượt cấp |

### 2.5 Scene

`Game.unity` là scene khởi động. Khi chạy, scene này nạp chồng hai scene còn lại.

```mermaid
flowchart TD
    G["Game.unity<br/>Dịch vụ, HUD, popup"] -->|nạp chồng| M["Map.unity<br/>Bản đồ, nhân vật Pim"]
    G -->|nạp chồng| C["Chapter01_Content.unity<br/>NPC, rương, quái, cửa"]
```

## 3. Kiến trúc hệ thống

```mermaid
flowchart LR
    subgraph Unity
        W[Webcam] --> R[AslRecognizer]
        R --> S["SignInputService<br/>xác minh, Sign Score"]
        S --> F["Flows<br/>trận đánh, học, hội thoại, luyện"]
        F --> P["PlayerProgress<br/>Sổ, EXP, nhật ký học"]
        P --> Q["SignQueue<br/>chọn ký hiệu cần ôn"]
        Q --> F
    end
    subgraph Python["Máy chủ Python"]
        MP[MediaPipe] --> AL["Mô hình chữ cái"]
        MP --> WD["Mô hình từ"]
    end
    R -->|"ảnh JPEG"| MP
    AL -->|JSON| R
    WD -->|JSON| R
```

Unity tự bật và tắt máy chủ Python.

| Mô hình | Đầu vào | Kiến trúc | Độ chính xác trên người ký chưa gặp |
|---|---|---|---|
| Chữ cái | Từng khung hình | 3 mạng MLP trên đặc trưng hình học bàn tay | 92,2% |
| Từ | Cả đoạn ký (tay, thân, mặt) | 6 mạng SignNet, 100 từ và lớp `NONE` | 93,94% |

`NONE` nghĩa là động tác không khớp từ nào trong bộ 100 từ.

## 4. Cấu trúc thư mục

Dự án từng có tên SignQuest, nên namespace và menu trong code vẫn dùng tên này.

```text
Tiny_Swords_ASL/
├── Assets/
│   ├── _GAME/                    # Toàn bộ phần nhóm phát triển
│   │   ├── ASLRecognition/       # Webcam, kết nối máy chủ, xác minh từ
│   │   ├── Game/                 # Logic chính
│   │   │   ├── Content/          #   Dữ liệu: ký hiệu, nhiệm vụ, hội thoại, vùng
│   │   │   ├── Flows/            #   Luồng: trận đánh, bài học, luyện tập, đền...
│   │   │   ├── Progress/         #   Tiến trình, lưu game, nhật ký học
│   │   │   ├── Quests/           #   Nhiệm vụ và sự kiện
│   │   │   ├── Review/           #   Chọn ký hiệu cần ôn (SignQueue)
│   │   │   ├── Signs/            #   Danh mục ký hiệu, gợi ý
│   │   │   ├── Tutorial/         #   Kiểm tra camera, hướng dẫn
│   │   │   └── World/            #   Điểm tương tác: NPC, rương, cửa, quái, trạm
│   │   ├── Gameplay/             # Thành phần dùng chung: khoá điều khiển, Sổ
│   │   ├── UI/                   # Màn hình, HUD, hiệu ứng, chấm Sign Score
│   │   ├── Scripts/              # Nhân vật, chiến đấu, bản đồ, công cụ Editor
│   │   ├── Audio/                # Nhạc và âm thanh
│   │   ├── DemoTools/            # Công cụ demo: nhảy cảnh, giả lập kết quả ký, đo fps
│   │   ├── Signs/Videos/         # Video mẫu của chữ cái và từ
│   │   ├── Prefabs/              # Môi trường, bản đồ, NPC
│   │   └── Scenes/               # Game, Map, Chapter01_Content, CombatDemo...
│   ├── Tiny Swords/              # Đồ hoạ môi trường và nhân vật
│   └── ...                       # HeroEditor4D, Epic Toon FX, Plugins
├── ASLServer~/                   # Máy chủ nhận diện (Unity không import thư mục này)
│   ├── asl_server/               #   Mã nguồn máy chủ
│   ├── models/                   #   Mô hình ONNX và MediaPipe
│   ├── labels/                   #   Nhãn chữ cái
│   ├── tests/                    #   Kiểm thử pytest
│   ├── setup_venv.ps1            #   Tạo môi trường Python
│   └── build.ps1                 #   Đóng gói thành .exe
├── Docs/                         # Tài liệu kỹ thuật
├── Packages/
└── ProjectSettings/
```

## 5. Cài đặt và chạy

**Yêu cầu:** Windows 10/11 64-bit, webcam, Git LFS, Unity 6000.3.9f1, Python 3.10–3.12 kèm py launcher. MediaPipe 0.10.14 không hỗ trợ Python 3.13.

1. Tải mã nguồn (ảnh và video nằm trên Git LFS):

   ```powershell
   git lfs install
   git clone -b Tan https://github.com/Tana-Tana/Tiny_Swords_ASL.git
   cd Tiny_Swords_ASL
   ```

2. Tạo môi trường Python, chỉ cần một lần:

   ```powershell
   powershell -ExecutionPolicy Bypass -File "ASLServer~\setup_venv.ps1"
   ```

3. Mở dự án bằng Unity, mở `Assets/_GAME/Scenes/Game.unity` rồi bấm **Play**.
4. Chờ máy chủ nhận diện khởi động, rồi làm theo bước kiểm tra camera. Để đầu, vai và hai tay nằm trong khung hình.

Nếu gặp lỗi camera hoặc máy chủ, xem [Docs/ASL_SETUP.md](Docs/ASL_SETUP.md).

## 6. Điều khiển

| Thao tác | Phím |
|---|---|
| Di chuyển | `WASD` hoặc phím mũi tên |
| Lướt | `Space` |
| Tương tác (NPC, rương, cửa, trạm) | `E` |
| Ra đòn, mở khoá, trả lời | **Ký trước webcam** |
| Xin gợi ý | `Tab` |
| Mở Sổ Ký Hiệu | `B` |
| Ẩn/hiện camera | `C` |
| Kết nối lại camera | `R` |
| Đóng popup | `Esc` |

## 7. Build và kiểm thử

**Build bản Windows:** đóng gói máy chủ trước, rồi build trong Unity bằng *File > Build Profiles > Windows*. Máy chủ được tự chép vào bản build, nên người chơi không cần cài Python.

```powershell
powershell -ExecutionPolicy Bypass -File "ASLServer~\build.ps1"
```

**Kiểm thử:**

- Unity: *Window > General > Test Runner > EditMode*.
- Máy chủ:

  ```powershell
  cd "ASLServer~"
  .venv\Scripts\python.exe -m pytest
  ```

## 8. Nguồn dữ liệu và tài nguyên

- **Dữ liệu huấn luyện từ:** GISLR và ASL Citizen (Microsoft Research). ASL Citizen chỉ cho phép dùng phi thương mại.
- **Video mẫu:** kênh YouTube [Learn How to Sign](https://www.youtube.com/@LearnHowtoSign) (chữ cái) và [@sign-language](https://www.youtube.com/@sign-language) (từ).
- **Đồ hoạ và hiệu ứng:** Tiny Swords (Pixel Frog), HeroEditor4D, Epic Toon FX.

Dự án phục vụ mục đích học tập và nghiên cứu. Tài nguyên của bên thứ ba thuộc về tác giả tương ứng.
