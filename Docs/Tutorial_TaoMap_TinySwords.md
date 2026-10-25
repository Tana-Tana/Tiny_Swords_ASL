# Tiny Swords — Hướng dẫn dựng map Top-down bằng Tilemap

*Layer · Tile động / tĩnh · Collider theo tầng · Kế hoạch thực hiện*

Tài liệu này được viết dựa trên chính các file trong Assets/Tiny Swords/Terrain của project (import settings, tile asset, animation, scene demo) và bộ “Unity Tile Guide” mà tác giả asset để kèm. Dành cho người **chưa từng dùng Tilemap**: đi từ khái niệm, đến từng bước bấm trong Unity, đến kế hoạch làm map theo giai đoạn.

Phiên bản Unity của project: **6000.3.7f1** · URP 17.3 · 2D Tilemap Extras 6.0.1 (đã có sẵn qua com.unity.feature.2d).

# Mục lục

- [1. Bộ asset Terrain có gì?](#1-bộ-asset-terrain-có-gì)
- [2. Tilemap trong 5 phút](#2-tilemap-trong-5-phút)
  - [Phím tắt Tile Palette (Window \> 2D \> Tile Palette)](#phím-tắt-tile-palette-window--2d--tile-palette)
- [3. Cách xếp layer](#3-cách-xếp-layer)
  - [3.1 Thứ tự của tác giả asset](#31-thứ-tự-của-tác-giả-asset)
  - [3.2 Cấu trúc đề xuất cho game top-down](#32-cấu-trúc-đề-xuất-cho-game-top-down)
- [4. Chuẩn bị scene](#4-chuẩn-bị-scene)
- [5. Vẽ map từng lớp](#5-vẽ-map-từng-lớp)
  - [5.1 Nước nền — Water_BG](#51-nước-nền--water_bg)
  - [5.2 Đất thấp — L0_Ground (Flat Ground, 16 mảnh)](#52-đất-thấp--l0_ground-flat-ground-16-mảnh)
  - [5.3 Bọt sóng — Water_Foam (tile động)](#53-bọt-sóng--water_foam-tile-động)
  - [5.4 Bóng đổ — L1_Shadow](#54-bóng-đổ--l1_shadow)
  - [5.5 Tầng cao — L1_Ground + L1_Cliff (Elevated Ground, 24 mảnh)](#55-tầng-cao--l1_ground--l1_cliff-elevated-ground-24-mảnh)
  - [5.6 Cầu thang](#56-cầu-thang)
- [6. Animation: nước, đá, bụi cây, cây](#6-animation-nước-đá-bụi-cây-cây)
  - [6.1 Animated Tile có sẵn (bọt sóng)](#61-animated-tile-có-sẵn-bọt-sóng)
  - [6.2 Tự tạo Animated Tile — ví dụ đá trong nước](#62-tự-tạo-animated-tile--ví-dụ-đá-trong-nước)
  - [6.3 GameObject + Animator — bụi cây, cây, vịt](#63-gameobject--animator--bụi-cây-cây-vịt)
  - [6.4 Rải prefab nhanh bằng Prefab Brush (tuỳ chọn)](#64-rải-prefab-nhanh-bằng-prefab-brush-tuỳ-chọn)
  - [6.5 Sắp xếp trước/sau theo trục Y (Y-sort)](#65-sắp-xếp-trướcsau-theo-trục-y-y-sort)
- [7. Vẽ nhanh bằng Rule Tile (auto-tile)](#7-vẽ-nhanh-bằng-rule-tile-auto-tile)
- [8. Collider theo từng tầng](#8-collider-theo-từng-tầng)
  - [8.1 Ý tưởng](#81-ý-tưởng)
  - [8.2 Cài đặt Tilemap va chạm](#82-cài-đặt-tilemap-va-chạm)
  - [8.3 Cài đặt nhân vật](#83-cài-đặt-nhân-vật)
  - [8.4 Lên/xuống tầng bằng cầu thang](#84-lênxuống-tầng-bằng-cầu-thang)
- [9. Kế hoạch thực hiện](#9-kế-hoạch-thực-hiện)
  - [Bí quyết cho map đẹp](#bí-quyết-cho-map-đẹp)
- [10. Lỗi thường gặp](#10-lỗi-thường-gặp)

# 1. Bộ asset Terrain có gì?

Mọi tile của Tiny Swords có kích thước **64×64 pixel**, và tất cả texture đều import với **Pixels Per Unit = 64**, Filter Mode = Point. Nghĩa là **1 tile = 1 unit Unity = 1 ô của Grid** — bạn giữ Grid Cell Size mặc định (1, 1) là khớp.

![Hình 1 — Các phần của tileset (Unity Tile Guide_01 của tác giả)](Tutorial_TaoMap_media/02cd787cff529dbac81e45b876680fce2ddfd7a1.png)

*Hình 1 — Các phần của tileset (Unity Tile Guide_01 của tác giả)*

| **File** | **Kích thước** | **Là gì** | **Cách dùng** |
|----|----|----|----|
| Tileset/Tilemap_color1…5.png | 576×384 (cắt sẵn 44 tile) | 5 màu cỏ. Mỗi sheet gồm Flat Ground, Elevated Ground (cỏ + vách đá), Stairs | Tile tĩnh, vẽ bằng Tile Palette |
| Tileset/Water Background color.png | 64×64 | Màu nước nền | Tile tĩnh, tô kín nền |
| Tileset/Water Foam.png | 3072×192 = 16 frame 192×192 | Bọt sóng vỗ bờ | **Tile động** — đã có sẵn Water Tile animated.asset (AnimatedTile) |
| Tileset/Shadow.png | 192×192 | Bóng đổ của tầng cao | Tile tĩnh, đặt dưới tầng cao |
| Tilemap Settings/Tilemap.prefab | — | **Tile Palette có sẵn**: đủ 5 màu × 44 tile + nước, bọt sóng, bóng | Mở trong cửa sổ Tile Palette và vẽ luôn |
| Tilemap Settings/Sliced Tiles/ | 220 file .asset | Tile asset của từng ô (Tilemap_colorX_N) | Palette trên đã dùng chúng |
| Decorations/Bushes | 1024×128 = 8 frame 128×128 | 4 loại bụi cây đung đưa | **GameObject + Animator** (controller có sẵn) |
| Decorations/Rocks in the Water | 1024×64 = 16 frame 64×64 | Đá nhấp nhô trong nước | GameObject + Animator, hoặc tự làm AnimatedTile (mục 6.2) |
| Decorations/Rubber Duck | 96×32 = 3 frame | Vịt cao su | GameObject + Animator |
| Decorations/Rocks | 64×64 | Đá tĩnh trên cỏ | Sprite tĩnh |
| Decorations/Clouds | 576×256 | Mây | Sprite tĩnh, đặt lớp trên cùng |
| Pawn and Resources/Wood/Trees | Tree1-2: 8 frame 192×256; Tree3-4: 8 frame 192×192 | Cây (có anim Idle + Chopped) và gốc cây | GameObject + Animator |

> [!WARNING]
> Shadow và Water Foam là sprite **192×192 (3×3 ô)** nhưng được đặt trên **một ô 64×64**. Phần thừa tràn ra 1 ô mỗi phía — đó là cố ý, để bọt sóng/bóng thò ra viền đảo. Đừng sửa kích thước.
>
> Mình đã kiểm tra các file .anim của bụi cây, đá nước, vịt và cây: **Loop Time đang tắt**. Nếu thấy anim chỉ chạy 1 lần rồi đứng yên, xem mục 6.3.

# 2. Tilemap trong 5 phút

Hãy hình dung như vẽ trên giấy kẻ ô, mỗi tờ giấy là trong suốt và xếp chồng lên nhau:

| **Khái niệm** | **Hiểu đơn giản** |
|----|----|
| **Grid** | Tờ giấy kẻ ô. Một GameObject cha, quy định kích thước ô (ở đây 1×1 unit). |
| **Tilemap** | Một tờ giấy trong suốt nằm trên Grid. Mỗi layer của map (nước, cỏ, bóng…) là một Tilemap riêng — là con của Grid. |
| **Tilemap Renderer** | Quyết định tờ giấy này vẽ trên/dưới tờ khác (Sorting Layer + Order in Layer). |
| **Tile** | Một “con dấu” chứa sprite. Có Tile thường (tĩnh), Animated Tile (động), Rule Tile (tự chọn hình theo ô xung quanh). |
| **Tile Palette** | Hộp con dấu. Bạn chọn tile trong palette rồi click lên Scene để đóng dấu vào Tilemap đang chọn. |
| **Tilemap Collider 2D** | Tự sinh va chạm từ các ô đã vẽ trên một Tilemap. |

## Phím tắt Tile Palette (Window \> 2D \> Tile Palette)

| **Phím** | **Công cụ** | **Dùng khi** |
|----|----|----|
| B | Paint brush | Vẽ từng ô |
| U | Box Fill | Kéo để tô một hình chữ nhật (tô nước nền, tô vùng cỏ) |
| G | Flood Fill | Đổ đầy vùng kín |
| I | Picker | Lấy mẫu tile từ Scene/palette (giữ Ctrl khi đang vẽ cũng được) |
| D | Eraser | Xoá ô (hoặc giữ Shift khi đang vẽ) |
| S / M | Select / Move | Chọn vùng / di chuyển vùng đã vẽ |
| \[ \] | Rotate | Xoay tile đang cầm |

> [!WARNING]
> Lỗi người mới hay gặp nhất: vẽ nhầm Tilemap. Cửa sổ Tile Palette có ô **Active Tilemap** — luôn nhìn ô này trước khi vẽ. Unity vẽ vào Tilemap đang được chọn ở đó, không phải object đang chọn trong Hierarchy.

# 3. Cách xếp layer

## 3.1 Thứ tự của tác giả asset

Scene Demo Terrain-Tiles.unity dùng đúng thứ tự trong hướng dẫn: mỗi Tilemap một Order in Layer từ 0 đến 8. Muốn thêm tầng cao thì lặp lại cặp **Shadow → Elevated Ground**.

![Hình 2 — Thứ tự layer của tác giả: BG → Foam → Flat → (Shadow → Elevated) lặp lại](Tutorial_TaoMap_media/9c753a26e10ac36c6e98de7a5989e474958cacb6.png)

*Hình 2 — Thứ tự layer của tác giả: BG → Foam → Flat → (Shadow → Elevated) lặp lại*

| **Order** | **Layer** | **Tile dùng** | **Động?** |
|----|----|----|----|
| 0 | BG Color | Water Background color | Tĩnh |
| 1 | Water Foam | Water Tile animated | **Động** (AnimatedTile) |
| 2 | Flat Ground | Tilemap_colorX, mảnh 1–16 | Tĩnh |
| 3 | Shadow | Shadow | Tĩnh |
| 4 | Elevated Ground (tầng 1) | Tilemap_colorY, mảnh 1–24 + Stairs | Tĩnh |
| 5 | Shadow | Shadow | Tĩnh |
| 6 | Elevated Ground (tầng 2) | Tilemap_colorZ | Tĩnh |
| 7, 8… | Shadow, Elevated… | lặp lại |  |

Cách này **đủ đẹp nếu chỉ để ngắm**. Nhưng khi có nhân vật đi lại thì gặp hai vấn đề: (1) nhân vật phải vẽ trên hay dưới vách đá tuỳ đang đứng ở tầng nào; (2) bụi cây, cây, nhân vật cần tự sắp xếp trước/sau theo trục Y. Vì vậy mình đề xuất cấu trúc dưới đây — **vẫn giữ đúng thứ tự vẽ của tác giả**, chỉ gom lại thành Sorting Layer theo tầng.

## 3.2 Cấu trúc đề xuất cho game top-down

Vào **Project Settings \> Tags and Layers \> Sorting Layers**, tạo theo thứ tự từ dưới lên (project hiện chỉ có Default):

```text
Default
Background ← nước, bọt sóng, đá trong nước
Level0 ← mặt đất thấp + mọi thứ đứng trên nó
Level1 ← tầng cao 1 + mọi thứ đứng trên nó
Level2 ← (nếu cần tầng 2)
Sky ← mây
```

Hierarchy của Grid:

```text
Grid (Cell Size 1,1,0)
├── Water_BG Sorting: Background Order 0
├── Water_Foam Sorting: Background Order 1
├── Water_Deco Sorting: Background Order 2 (đá nước dạng tile, tuỳ chọn)
├── L0_Ground Sorting: Level0 Order -10
├── L1_Shadow Sorting: Level0 Order -6
├── L1_Cliff Sorting: Level0 Order -5 (vách đá 17–24 + cầu thang)
├── L1_Ground Sorting: Level1 Order -10 (mặt cỏ tầng 1, mảnh 1–16)
├── L2_Shadow Sorting: Level1 Order -6
├── L2_Cliff Sorting: Level1 Order -5
├── L2_Ground Sorting: Level2 Order -10
├── Collision_L0 (Renderer tắt) — xem mục 8
└── Collision_L1 (Renderer tắt)
Objects_L0 (bụi, cây, đá… Sorting: Level0 Order 0)
Objects_L1 (Sorting: Level1 Order 0)
Clouds (Sorting: Sky)
```

> [!IMPORTANT]
> **Quy tắc cần nhớ**
>
> **Bóng và vách đá của tầng N thuộc Sorting Layer của tầng N−1**, vì chúng “đứng” trên mặt đất tầng dưới. Chỉ **mặt cỏ trên đỉnh** của tầng N mới thuộc Sorting Layer tầng N.
>
> Tilemap luôn có Order âm, object/nhân vật Order 0 → trong cùng một tầng, nhân vật luôn vẽ trên mặt đất.
>
> Kết quả: nhân vật đứng dưới chân vách → vẽ **đè lên** vách (đúng). Nhân vật đi ra sau lưng một tầng cao → bị mặt cỏ tầng cao **che** (đúng). Nhân vật đứng trên đỉnh → vẽ trên mọi thứ của tầng dưới (đúng).

So với scene demo, khác biệt duy nhất là vách đá (mảnh 17–24) được tách ra một Tilemap riêng L1_Cliff thay vì nằm chung với cỏ. Thứ tự vẽ không đổi: Shadow → Cliff → Grass.

> [!TIP]
> Tác giả khuyên dùng **màu cỏ khác nhau cho mỗi tầng** (ví dụ tầng thấp color1, tầng 1 color2) để người chơi nhìn ra độ cao. 5 sheet màu dùng chung một bố cục nên bạn đổi màu thoải mái.

# 4. Chuẩn bị scene

1.  Tạo scene mới, ví dụ Assets/\_GAME/Scenes/Map01.unity.

2.  Tạo các Sorting Layer như mục 3.2.

3.  Hierarchy → chuột phải → **2D Object \> Tilemap \> Rectangular**. Unity tạo Grid và một Tilemap con. Đổi tên Tilemap đó thành Water_BG.

4.  Chuột phải vào Grid → **2D Object \> Tilemap \> Rectangular** để tạo thêm từng Tilemap còn lại. Đặt tên và chỉnh **Tilemap Renderer \> Sorting Layer / Order in Layer** đúng bảng 3.2.

5.  Mở **Window \> 2D \> Tile Palette**. Ở dropdown palette chọn **Tilemap** — đây là palette tác giả làm sẵn trong Terrain/Tileset/Tilemap Settings/Tilemap.prefab, có đủ 5 màu, nước nền, bọt sóng động và bóng.

6.  Camera: Main Camera để Projection = Orthographic. Nên đặt Background = màu nước (dùng Picker chấm vào Water Background color.png) để vùng ngoài map vẫn là biển.

> [!TIP]
> Muốn palette gọn hơn, có thể tạo palette riêng: trong cửa sổ Tile Palette chọn **Create New Palette** (Grid: Rectangle, Cell Size: Automatic), rồi kéo các tile cần dùng từ palette gốc hoặc kéo thẳng file Tilemap_color2.png vào — Unity tạo tile mới và giữ bố cục như trong sheet.
>
> Đừng sửa trực tiếp palette gốc và scene demo của asset; nếu muốn thử nghiệm, Duplicate (Ctrl+D) ra bản riêng trong \_GAME.

# 5. Vẽ map từng lớp

Luôn vẽ **từ dưới lên**: nước → đất thấp → bọt sóng → tầng cao → cầu thang. Vẽ xong lớp nào bấm Play kiểm tra lớp đó.

## 5.1 Nước nền — Water_BG

1.  Active Tilemap = Water_BG. Chọn tile **Water Background color** trong palette.

2.  Chọn Box Fill (U), kéo một hình chữ nhật lớn hơn kích thước map dự định vài ô mỗi phía (ví dụ map 40×30 thì tô 50×40).

## 5.2 Đất thấp — L0_Ground (Flat Ground, 16 mảnh)

Flat Ground có 16 mảnh, nằm ở 4 cột bên trái của sheet. Số trong bảng dưới khớp với số trong hình hướng dẫn của tác giả:

|        |        |        |        |
|:------:|:------:|:------:|:------:|
| **1**  | **2**  | **3**  | **13** |
| **4**  | **5**  | **6**  | **14** |
| **7**  | **8**  | **9**  | **15** |
| **10** | **11** | **12** | **16** |

| **Mảnh**   | **Dùng ở đâu**                                             |
|------------|------------------------------------------------------------|
| 5          | Ô giữa — bao quanh bởi đất cả 4 phía                       |
| 1, 2, 3    | Hàng trên cùng của khối đất: góc trái, cạnh trên, góc phải |
| 4, 6       | Cạnh trái, cạnh phải                                       |
| 7, 8, 9    | Hàng dưới cùng: góc trái, cạnh dưới, góc phải              |
| 10, 11, 12 | Dải ngang rộng 1 ô: đầu trái, giữa, đầu phải               |
| 13, 14, 15 | Dải dọc rộng 1 ô: đầu trên, giữa, đầu dưới                 |
| 16         | Một ô đứng riêng (đảo 1×1)                                 |

![Hình 3 — Ví dụ dùng đủ 16 mảnh Flat Ground](Tutorial_TaoMap_media/b578dc0b4d89a430b57a4a6fb20888f864a53a1d.png)

*Hình 3 — Ví dụ dùng đủ 16 mảnh Flat Ground*

Cách vẽ nhanh: dùng Box Fill tô khối bằng mảnh 5, sau đó dùng Brush đi viền lại bằng các mảnh 1–4, 6–9. Cách nhanh hơn nữa là dùng **Rule Tile** để Unity tự chọn mảnh (mục 7) — nên làm sau khi đã quen tay vẽ thủ công.

## 5.3 Bọt sóng — Water_Foam (tile động)

1.  Active Tilemap = Water_Foam. Chọn tile **Water Tile animated** (ô bọt trắng trong palette).

2.  Tô lên **mọi ô đất có chạm nước** — tức là đúng các ô viền của đảo (kể cả ô vách đá tầng cao đứng sát nước). Có thể tô cả toàn bộ đảo cho nhanh, phần giữa bị đất che nên không thấy.

3.  Bấm Play: bọt sóng chuyển động.

![Hình 4 — Bọt sóng: sprite 192×192 đặt trên ô 64×64, thò ra viền đảo](Tutorial_TaoMap_media/b21680a2478457c2614e5bde3061cc4a687ec485.png)

*Hình 4 — Bọt sóng: sprite 192×192 đặt trên ô 64×64, thò ra viền đảo*

Tile này đã được tác giả cấu hình: 16 frame, **Min Speed 9 – Max Speed 11** khung/giây. Mỗi ô được Unity bốc một tốc độ ngẫu nhiên trong khoảng đó nên các ô không chuyển động đồng loạt — đúng như hướng dẫn “mỗi Water Foam bắt đầu ở frame khác nhau”.

## 5.4 Bóng đổ — L1_Shadow

Bóng giúp tầng cao trông “nổi” lên. Quy tắc của tác giả: đặt bóng **trùng vùng cỏ đi lại được của tầng cao, rồi dịch xuống đúng 1 ô**.

1.  Vẽ phác vùng tầng cao trước (bước 5.5), rồi quay lại Tilemap L1_Shadow.

2.  Chọn tile **Shadow**, tô đúng hình vùng cỏ của tầng cao nhưng lệch xuống 1 ô. Phần trên bị cỏ che, phần thò ra dưới chân vách tạo bóng đổ.

![Hình 5 — Bóng 192×192 đặt trên lưới 64×64, dịch xuống 1 ô](Tutorial_TaoMap_media/e7067d5f4cf0cea3d204af07b92a50f3e4e1a490.png)

*Hình 5 — Bóng 192×192 đặt trên lưới 64×64, dịch xuống 1 ô*

## 5.5 Tầng cao — L1_Ground + L1_Cliff (Elevated Ground, 24 mảnh)

Elevated Ground nằm ở các cột bên phải của sheet. Mảnh 1–16 (mặt cỏ) dùng **y hệt** Flat Ground. Thêm 2 hàng vách đá:

|        |        |        |        |
|:------:|:------:|:------:|:------:|
| **1**  | **2**  | **3**  | **13** |
| **4**  | **5**  | **6**  | **14** |
| **7**  | **8**  | **9**  | **15** |
| **10** | **11** | **12** | **16** |
| **17** | **18** | **19** | **20** |
| **21** | **22** | **23** | **24** |

| **Mảnh** | **Ý nghĩa** | **Vẽ vào** |
|----|----|----|
| 1–16 | Mặt cỏ trên đỉnh | L1_Ground |
| 17, 18, 19 / 20 | Vách đá **đứng trên đất** (chân vách là cỏ): trái, giữa, phải / vách rộng 1 ô | L1_Cliff |
| 21, 22, 23 / 24 | Vách đá **đứng dưới nước** (chân vách là nước): trái, giữa, phải / rộng 1 ô | L1_Cliff |

1.  Trên L1_Ground, vẽ khối mặt cỏ (giống 5.2) bằng màu khác với tầng thấp.

2.  Trên L1_Cliff, ngay **dưới hàng cỏ cuối cùng** (hàng 7-8-9), vẽ một hàng vách: chọn 17-18-19 nếu bên dưới là đất, 21-22-23 nếu bên dưới là nước. Khối rộng 1 ô thì dùng 20 hoặc 24.

3.  Vách có thể dài hơn 1 hàng (chồng nhiều hàng) cho tầng trông cao hơn — hình ví dụ của tác giả có chỗ dùng 2 hàng.

4.  Thêm bóng (5.4). Nếu vách chạm nước, nhớ tô bọt sóng dưới các ô vách (5.3).

![Hình 6 — Elevated Ground: vách 17–20 nối xuống đất, 21–24 nối xuống nước](Tutorial_TaoMap_media/8279afa68c84f3c0e93bf8030a68ff4bec45b8dd.png)

*Hình 6 — Elevated Ground: vách 17–20 nối xuống đất, 21–24 nối xuống nước*

## 5.6 Cầu thang

Cầu thang là 2 mảnh hình tam giác (trái và phải) ở hàng dưới của phần Flat Ground trong sheet, đặt sát cạnh trái hoặc phải của tầng cao. Vẽ vào L1_Cliff (cùng nhóm với vách).

- Cầu thang **cạnh vùng đi được** (không cạnh vách): chỉ cần **1 mảnh cỏ giữa (mảnh 5)** của tầng cao ở trên để nối (Ví dụ 1).

- Cầu thang **cạnh vách đá**: cần **2 mảnh** — một nối phần cỏ phía trên, một nối phần chân vách phía dưới (Ví dụ 2).

![Hình 7 — Ghép cầu thang đúng (✓) và sai (✗)](Tutorial_TaoMap_media/9b88cf90ad3bfdcb4ae7f7941eadb907589d59f4.png)

*Hình 7 — Ghép cầu thang đúng (✓) và sai (✗)*

# 6. Animation: nước, đá, bụi cây, cây

Tiny Swords dùng **2 cách** làm chuyển động, và bạn cần phân biệt rõ:

|  | **Animated Tile** | **GameObject + Animator** |
|----|----|----|
| Là gì | Một tile tự đổi sprite theo thời gian, vẽ bằng Tile Palette | Một object có SpriteRenderer + Animator chạy file .anim |
| Trong asset | Water Tile animated (bọt sóng) | Bụi cây, đá nước, vịt, cây (có sẵn .anim + .controller) |
| Ưu điểm | Vẽ hàng trăm ô cực nhanh, rất nhẹ | Có collider riêng, tự sort trước/sau nhân vật, đổi state (ví dụ cây bị chặt) |
| Hợp với | Thứ phẳng, nằm dưới nhân vật, cỡ 1 ô: bọt sóng, đá nhỏ trong nước | Thứ nhô lên cao hơn 1 ô hoặc cần tương tác: bụi, cây, vịt |

## 6.1 Animated Tile có sẵn (bọt sóng)

Không cần làm gì thêm — chọn trong palette và vẽ như tile thường (mục 5.3). Tile animation chạy khi bấm **Play**; trong Scene view lúc chưa Play có thể đứng yên, đó là bình thường.

Các thông số trong Inspector của Water Tile animated.asset:

- **Animated Sprites**: 16 sprite cắt từ Water Foam.png.

- **Min/Max Speed**: tốc độ (frame/giây) ngẫu nhiên cho mỗi ô — để khoảng hẹp như 9–11 sẽ tự nhiên.

- **Start Time / Start Frame**: frame bắt đầu. Để 0 vì đã có speed ngẫu nhiên.

- Tilemap component cũng có **Animation Frame Rate** (mặc định 1) — hệ số nhân tốc độ cho cả Tilemap.

## 6.2 Tự tạo Animated Tile — ví dụ đá trong nước

Đá trong nước (Water Rocks) là 16 frame **64×64** = vừa khít 1 ô, nên làm thành tile để rải lên biển rất tiện:

1.  Project → chuột phải vào thư mục của bạn (ví dụ \_GAME/Tiles) → **Create \> 2D \> Tiles \> Animated Tile**. Đặt tên WaterRock1_Anim.

2.  Mở rộng Water Rocks_01.png trong Project (bấm mũi tên) để thấy 16 sprite con. Chọn sprite đầu, Shift+click sprite cuối, **kéo cả 16 vào ô Animated Sprites**.

3.  Min Speed = 9, Max Speed = 11 (file .anim gốc chạy 10 frame/giây).

4.  Kéo tile vừa tạo vào palette, vẽ lên Tilemap Water_Deco. Lặp lại cho Water Rocks_02–04.

## 6.3 GameObject + Animator — bụi cây, cây, vịt

Cách dựng một prefab trang trí động đẹp và tự sort đúng với nhân vật:

```text
Bush1 (root) ← đặt ở CHÂN bụi cây
│ Sorting Group (Sorting Layer: Level0, Order 0)
│ (tuỳ chọn) Collider2D nhỏ ở gốc
└── Visual ← Local Position Y = +0.5…+1 (để chân sprite chạm root)
Sprite Renderer (sprite: frame đầu của Bush 1.png)
Animator (Controller: Bush 1.controller)
RandomAnimStart (script bên dưới)
```

1.  Kéo sprite Bush 1_0 (frame đầu của Bush 1.png) vào Hierarchy → đổi tên thành Visual.

2.  Add Component **Animator**, kéo Terrain/Decorations/Bushes/Bush 1 Animation/Bush 1.controller vào ô Controller.

3.  Tạo GameObject rỗng Bush1, cho Visual làm con. Dịch Visual lên sao cho gốc bụi cây nằm đúng vị trí của Bush1.

4.  Thêm **Sorting Group** vào Bush1, Sorting Layer = Level0 (hoặc Level1 nếu đặt trên tầng cao).

5.  Kéo Bush1 vào thư mục \_GAME/Prefabs/Environment để thành prefab. Làm tương tự cho Bush 2–4, Tree 1–4 (dùng state Idle), Rubber duck.

> [!IMPORTANT]
> **Sửa lỗi: anim chạy 1 lần rồi đứng yên**
>
> Các file .anim của asset đang có **Loop Time = tắt** (mình đã kiểm tra trong file). Chọn từng file .anim (ví dụ Bush 1 Animation.anim, Rock 1 Animation.anim, Rubber duck Animation.anim, Tree 1_Idle.anim) → Inspector → **tick Loop Time**.

Để mỗi bụi cây không đung đưa đồng loạt như robot, gắn script này vào object có Animator:

```csharp
using UnityEngine;

// Cho mỗi bụi cây / cây / đá bắt đầu anim ở thời điểm ngẫu nhiên
[RequireComponent(typeof(Animator))]
public class RandomAnimStart : MonoBehaviour
{
    [SerializeField] private Vector2 speedRange = new(0.9f, 1.1f);

    private void Start()
    {
        var animator = GetComponent<Animator>();
        var state = animator.GetCurrentAnimatorStateInfo(0);
        animator.Play(state.fullPathHash, 0, Random.value);
        animator.speed = Random.Range(speedRange.x, speedRange.y);
    }
}
```

## 6.4 Rải prefab nhanh bằng Prefab Brush (tuỳ chọn)

Tilemap Extras có **Prefab Brush**: Project → Create \> 2D \> Brushes \> Prefab Brush, kéo các prefab bụi cây vào danh sách. Trong Tile Palette đổi brush ở dropdown phía dưới sang brush này, rồi click lên Scene để “đóng dấu” prefab theo lưới. Bật tuỳ chọn random để rải ngẫu nhiên giữa nhiều loại bụi.

## 6.5 Sắp xếp trước/sau theo trục Y (Y-sort)

Để nhân vật đi ra sau cây thì bị cây che, đi ra trước thì che cây:

- Nếu project dùng **2D Renderer** của URP: mở asset Renderer 2D Data → **Transparency Sort Mode = Custom Axis**, **Transparency Sort Axis = (0, 1, 0)**.

- Nếu không dùng 2D Renderer: Project Settings \> Graphics → Transparency Sort Mode = Custom Axis, Axis = (0, 1, 0). (Hiện project đang để mặc định.)

- Mọi object cần sort với nhau phải **cùng Sorting Layer và cùng Order**; Unity so sánh vị trí Y của root (nhờ Sorting Group, root đặt ở chân).

- Nhân vật HeroEditor4D gồm nhiều Sprite Renderer → thêm **Sorting Group** vào root nhân vật (Sorting Layer Level0) để cả cụm sort như một khối.

# 7. Vẽ nhanh bằng Rule Tile (auto-tile)

Rule Tile tự chọn đúng mảnh 1–16 dựa vào 4 ô kề (trên/phải/dưới/trái). Bạn chỉ việc quét chuột, viền đảo tự hiện. 16 mảnh của Tiny Swords khớp chính xác với 16 tổ hợp của 4 hướng, nên làm một lần là dùng mãi.

1.  Project → **Create \> 2D \> Tiles \> Rule Tile**, đặt tên FlatGround_Color1.

2.  **Default Sprite** = mảnh 5.

3.  Bấm **+** để thêm 16 rule. Mỗi rule: chọn Sprite, rồi click vào lưới 3×3 quanh ô giữa — click 1 lần ra **mũi tên xanh (This = có đất)**, click 2 lần ra **dấu X đỏ (Not This = không có đất)**. **Bỏ trống 4 ô chéo.**

4.  Kéo Rule Tile vào palette, vẽ vào L0_Ground.

| **Mảnh** | **Trên** | **Phải** | **Dưới** | **Trái** |
|----------|----------|----------|----------|----------|
| 1        | ✗        | ✓        | ✓        | ✗        |
| 2        | ✗        | ✓        | ✓        | ✓        |
| 3        | ✗        | ✗        | ✓        | ✓        |
| 4        | ✓        | ✓        | ✓        | ✗        |
| 5        | ✓        | ✓        | ✓        | ✓        |
| 6        | ✓        | ✗        | ✓        | ✓        |
| 7        | ✓        | ✓        | ✗        | ✗        |
| 8        | ✓        | ✓        | ✗        | ✓        |
| 9        | ✓        | ✗        | ✗        | ✓        |
| 10       | ✗        | ✓        | ✗        | ✗        |
| 11       | ✗        | ✓        | ✗        | ✓        |
| 12       | ✗        | ✗        | ✗        | ✓        |
| 13       | ✗        | ✗        | ✓        | ✗        |
| 14       | ✓        | ✗        | ✓        | ✗        |
| 15       | ✓        | ✗        | ✗        | ✗        |
| 16       | ✗        | ✗        | ✗        | ✗        |

✓ = mũi tên xanh (This), ✗ = dấu X đỏ (Not This).

> [!TIP]
> Làm xong cho color1, bấm Ctrl+D nhân bản Rule Tile và chỉ đổi Sprite sang màu khác — các rule giữ nguyên.
>
> Có thể dùng cùng kiểu Rule Tile cho mặt cỏ tầng cao (L1_Ground). Vách đá và cầu thang vẫn nên đặt tay vì cần quyết định đất hay nước bên dưới.

# 8. Collider theo từng tầng

## 8.1 Ý tưởng

Thay vì gắn collider vào Tilemap hình ảnh (viền sprite lởm chởm, khó kiểm soát), ta làm **Tilemap va chạm riêng, vô hình**, mỗi tầng một cái. Bạn tô ô nào thì ô đó là tường. Dễ hiểu, dễ sửa, và bật/tắt theo tầng được.

| **Tilemap** | **Tô vào những ô nào** | **Bật khi** |
|----|----|----|
| Collision_L0 | • Một dải ô nước ngay sát bờ (không cần tô cả biển)<br>• Toàn bộ chân đế tầng cao: các ô cỏ đỉnh + các ô vách<br>• **Trừ** các ô cầu thang | Nhân vật ở tầng thấp |
| Collision_L1 | • Vòng ô bao quanh mặt cỏ tầng 1 (chỗ sẽ “rơi xuống”) — phía nam chính là hàng vách<br>• **Trừ** ô đầu cầu thang | Nhân vật ở tầng 1 |

## 8.2 Cài đặt Tilemap va chạm

1.  Tạo Tilemap Collision_L0 dưới Grid. Chọn tile bất kỳ hình vuông đầy ô — dùng luôn **Water Background color** là được.

2.  Tilemap component → **Color** = đỏ, alpha ~40% để dễ nhìn khi chỉnh. Khi xong, **tắt Tilemap Renderer** (bỏ tick) để vô hình trong game.

3.  Add Component **Tilemap Collider 2D**. Ở mục **Composite Operation** chọn **Merge** (Unity 6 thay cho ô “Used By Composite” cũ).

4.  Add Component **Composite Collider 2D** → Unity tự thêm Rigidbody2D: đặt **Body Type = Static**. Geometry Type = **Polygons**.

5.  Lặp lại cho Collision_L1, và **tắt component Composite Collider 2D của L1 lúc bắt đầu** (nhân vật xuất phát ở tầng thấp).

Composite gộp hàng trăm ô vuông thành vài khối lớn → nhân vật trượt dọc tường mượt, không bị vấp ở khe giữa các ô.

## 8.3 Cài đặt nhân vật

Player.cs của project đã dùng Rigidbody2D và linearVelocity, rất hợp. Kiểm tra:

- Rigidbody2D: **Dynamic**, **Gravity Scale = 0**, **Freeze Rotation Z**, Interpolate = **Interpolate**, Collision Detection = **Continuous**.

- Collider của nhân vật chỉ bao **phần chân**: CapsuleCollider2D nằm ngang, khoảng 0.6×0.3 unit. Như vậy đầu nhân vật có thể chồng lên vách/cây phía trên — đúng cảm giác top-down.

- Cây, đá to: gắn BoxCollider2D/CircleCollider2D nhỏ ở **gốc** trong prefab. Bụi cây thường để đi xuyên qua.

## 8.4 Lên/xuống tầng bằng cầu thang

Đặt 2 vùng trigger (GameObject + BoxCollider2D, tick **Is Trigger**): một ở **chân** cầu thang, một ở **đỉnh** cầu thang. Khi nhân vật chạm trigger, ta bật bộ va chạm của tầng mới, tắt bộ của tầng cũ và đổi Sorting Layer của nhân vật.

```csharp
using UnityEngine;
using UnityEngine.Rendering;

// Gắn lên BoxCollider2D (Is Trigger) ở chân hoặc đỉnh cầu thang
public class ElevationTrigger : MonoBehaviour
{
    [SerializeField] private Collider2D[] enableColliders; // va chạm của tầng sắp tới
    [SerializeField] private Collider2D[] disableColliders; // va chạm của tầng vừa rời
    [SerializeField] private string sortingLayer = "Level1";

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        foreach (var c in enableColliders) c.enabled = true;
        foreach (var c in disableColliders) c.enabled = false;

        var group = other.GetComponentInParent<SortingGroup>();
        if (group) group.sortingLayerName = sortingLayer;
    }
}
```

| **Trigger** | **enableColliders** | **disableColliders** | **sortingLayer** |
|----|----|----|----|
| Đỉnh cầu thang | Composite của Collision_L1 | Composite của Collision_L0 | Level1 |
| Chân cầu thang | Composite của Collision_L0 | Composite của Collision_L1 | Level0 |

> [!WARNING]
> Nhân vật phải có Tag **Player** và có Sorting Group (mục 6.5).
>
> Đặt trigger ở **hai đầu** cầu thang, các ô cầu thang ở giữa không được tô trong cả hai Tilemap va chạm.
>
> Cách bật/tắt collider này phù hợp game 1 người chơi. Nếu sau này NPC cũng leo tầng, chuyển sang dùng Physics Layer cho từng tầng + Layer Collision Matrix và đổi layer của từng nhân vật.

# 9. Kế hoạch thực hiện

Chia nhỏ để lúc nào cũng có một map chạy được. Mỗi giai đoạn có tiêu chí “xong” rõ ràng — đạt rồi mới sang bước sau.

| **\#** | **Giai đoạn** | **Việc làm** | **Xong khi** |
|----|----|----|----|
| 0 | Làm quen (30 phút) | Mở Demo Terrain-Tiles.unity, bật/tắt từng Tilemap để thấy vai trò từng lớp. Thử vẽ vài ô ở scene nháp. | Hiểu Active Tilemap, B/U/I/D |
| 1 | Khung scene (30 phút) | Sorting Layers, Grid, đủ các Tilemap như mục 3.2, camera | Hierarchy giống sơ đồ 3.2 |
| 2 | Đảo 1 tầng (1 giờ) | Nước nền → đất thấp (vẽ tay) → bọt sóng | Play: thấy đảo, sóng chuyển động |
| 3 | Rule Tile (1 giờ, nên làm) | Tạo Rule Tile mặt cỏ cho 1–2 màu, vẽ lại đảo bằng Rule Tile | Quét chuột là viền tự đúng |
| 4 | Tầng cao (1–2 giờ) | Mặt cỏ tầng 1 (màu khác), vách 17–24, bóng, bọt dưới vách chạm nước, cầu thang | Nhìn rõ độ cao, cầu thang ghép đúng hình 7 |
| 5 | Trang trí động (1 giờ) | Tick Loop Time, làm prefab bụi/cây/vịt, Animated Tile đá nước, cài Y-sort, RandomAnimStart | Bụi/cây đung đưa lệch nhịp, nhân vật đi sau cây bị che |
| 6 | Va chạm tầng thấp (1 giờ) | Collision_L0 + cài Rigidbody/collider nhân vật | Không đi xuống nước, không xuyên vách, trượt tường mượt |
| 7 | Leo tầng (1–2 giờ) | Collision_L1 + 2 ElevationTrigger mỗi cầu thang | Lên/xuống cầu thang đúng, không rơi khỏi tầng, sorting đúng |
| 8 | Hoàn thiện | Mây (Sky), Cinemachine Confiner 2D giới hạn camera trong map, Pixel Perfect | Không lộ mép map, không có đường kẻ giữa tile |

## Bí quyết cho map đẹp

- Bờ biển **không thẳng**: lồi lõm, thêm vài đảo nhỏ 1×1 (mảnh 16) và dải hẹp (10–15) — đó là lý do tác giả vẽ đủ 16 mảnh.

- Mỗi tầng một màu cỏ; tầng cao nên nhỏ hơn tầng dưới, đừng phủ kín.

- Không bỏ quên bọt sóng ở **bất kỳ** chỗ nào đất chạm nước, kể cả chân vách 21–24.

- Bụi cây đặt theo cụm 2–3 cái lệch nhau, cây dọc mép đảo và chân vách; chừa đường đi rõ ràng.

- Rải đá nước và vài con vịt ở biển để mặt nước không trống.

- Mây đặt lớp Sky, alpha khoảng 60–80%, có thể cho trôi chậm bằng script đơn giản.

# 10. Lỗi thường gặp

| **Hiện tượng** | **Nguyên nhân** | **Cách sửa** |
|----|----|----|
| Vẽ mà không thấy gì / hiện ở lớp khác | Sai Active Tilemap, hoặc lớp đó bị lớp khác che | Kiểm tra Active Tilemap; kiểm tra Sorting Layer/Order theo mục 3.2 |
| Bọt sóng che mất cỏ | Water_Foam có Order cao hơn đất | Foam phải ở Background, dưới tất cả lớp đất |
| Nước không chuyển động | Đang ở Edit mode, hoặc dùng nhầm tile tĩnh | Bấm Play; đảm bảo dùng Water Tile animated |
| Bụi cây rung 1 lần rồi đứng yên | Loop Time tắt trong .anim | Tick Loop Time (mục 6.3) |
| Bụi cây rung đồng loạt | Tất cả bắt đầu cùng lúc | Script RandomAnimStart |
| Đường kẻ mảnh giữa các tile khi camera di chuyển | Làm tròn sub-pixel | Thêm Pixel Perfect Camera (Assets PPU = 64) hoặc extension CinemachinePixelPerfect; hoặc gom tileset vào Sprite Atlas có padding |
| Nhân vật bị vách đá che khi đứng dưới chân vách | Vách nằm chung Sorting Layer với tầng trên | Tách vách ra L1_Cliff thuộc Level0 (mục 3.2) |
| Nhân vật đi sau cây vẫn vẽ đè cây | Chưa bật Custom Axis, hoặc pivot ở giữa sprite | Mục 6.5; root prefab đặt ở chân + Sorting Group |
| Nhân vật kẹt/giật ở mép tường | Mỗi ô một collider riêng | Dùng Composite Collider 2D (Merge); collider nhân vật dạng capsule |
| Nhân vật xoay vòng khi va chạm | Chưa khoá xoay | Rigidbody2D → Freeze Rotation Z |

Chúc bạn dựng map vui! Khi làm xong giai đoạn 2, mở lại tài liệu này ở mục 7 để tăng tốc bằng Rule Tile.
