## **PHẦN ĐẦU**

- Bìa  
- Nhận xét, đánh giá, cho điểm (của giảng viên hướng dẫn)  
- Nhận xét, đánh giá, cho điểm (của giảng viên phản biện)  
- Lời cảm ơn  
- Mục lục  
- Danh mục bảng  
- Danh mục hình ảnh  
- Danh mục từ viết tắt

### Danh mục từ viết tắt

| Từ viết tắt | Tiếng Anh | Ý nghĩa |
|---|---|---|
| AI | Artificial Intelligence | Trí tuệ nhân tạo |
| ASL | American Sign Language | Ngôn ngữ ký hiệu Mỹ |
| VSL | Vietnamese Sign Language | Ngôn ngữ ký hiệu Việt Nam |
| CNN | Convolutional Neural Network | Mạng nơ-ron tích chập |
| LSTM | Long Short-Term Memory | Mạng bộ nhớ dài–ngắn hạn |
| ECA | Efficient Channel Attention | Cơ chế chú ý kênh hiệu quả |
| ONNX | Open Neural Network Exchange | Định dạng trao đổi mô hình mạng nơ-ron mở |
| GISLR | Google – Isolated Sign Language Recognition | Bộ dữ liệu/cuộc thi nhận diện ký hiệu đơn lẻ của Google trên Kaggle |
| TAR | True Accept Rate | Tỉ lệ chấp nhận đúng |
| FAR | False Accept Rate | Tỉ lệ chấp nhận sai |
| ECE | Expected Calibration Error | Sai số hiệu chỉnh kỳ vọng |
| FPS | Frames Per Second | Số khung hình mỗi giây |
| HUD | Heads-Up Display | Giao diện hiển thị thông tin trên màn chơi |
| UI | User Interface | Giao diện người dùng |
| UGUI | Unity GUI | Hệ thống giao diện dựa trên Canvas của Unity |
| URP | Universal Render Pipeline | Đường ống kết xuất đa dụng của Unity |
| RPG | Role-Playing Game | Trò chơi nhập vai |
| NPC | Non-Player Character | Nhân vật không do người chơi điều khiển |
| EXP | Experience Points | Điểm kinh nghiệm |
| JSON / JSONL | JavaScript Object Notation / JSON Lines | Định dạng dữ liệu văn bản / mỗi dòng một bản ghi JSON |
| SUS | System Usability Scale | Thang đo khả năng sử dụng hệ thống |
| GDD | Game Design Document | Tài liệu thiết kế trò chơi |

## **MỞ ĐẦU**

**1. Lý do chọn đề tài**

Ngôn ngữ ký hiệu là phương tiện giao tiếp chính của cộng đồng người Điếc và người khiếm thính. Tuy vậy, số người nghe biết ngôn ngữ ký hiệu còn rất ít, khiến người Điếc gặp rào cản trong giao tiếp hằng ngày, học tập và làm việc. Muốn thu hẹp khoảng cách này, cần có thêm nhiều người nghe chủ động học ngôn ngữ ký hiệu.

Khó khăn lớn nhất của người tự học là thiếu phản hồi. Phần lớn tài liệu hiện nay là từ điển video hoặc khoá học quay sẵn: người học xem rồi tự bắt chước, nhưng không biết mình ký đúng hay sai nếu không có giáo viên bên cạnh. Ngoài ra, việc học từ vựng ký hiệu đòi hỏi lặp lại nhiều lần, dễ gây nhàm chán và khó duy trì động lực.

Những năm gần đây, hai hướng công nghệ mở ra lời giải cho bài toán trên. Thứ nhất, các thư viện ước lượng tư thế như MediaPipe cho phép trích xuất toạ độ bàn tay và cơ thể từ webcam thông thường theo thời gian thực, giúp nhận diện ký hiệu mà không cần thiết bị chuyên dụng. Thứ hai, game hoá (gamification) và trò chơi giáo dục đã được chứng minh có tác động tích cực tới động lực và kết quả học tập. Kết hợp hai hướng này, có thể xây dựng một trò chơi trong đó mỗi hành động của người chơi là một lần ký thật trước camera, được AI chấm điểm và phản hồi tức thì.

Xuất phát từ những lý do trên, nhóm chọn đề tài **"Xây dựng trò chơi học ngôn ngữ ký hiệu tích hợp AI"**, với sản phẩm là trò chơi phiêu lưu nhập vai 2D **SignQuest**.

**2. Mục tiêu của đề tài**

- Xây dựng hai mô hình nhận diện ngôn ngữ ký hiệu Mỹ (ASL) chạy thời gian thực trên webcam: mô hình chữ cái (ký hiệu tĩnh, 26 chữ cái) và mô hình từ (ký hiệu chuyển động, 100 từ).
- Tích hợp hai mô hình vào trò chơi Unity sao cho mọi tương tác chính (trò chuyện, đánh quái, mở rương, mở cổng) đều thực hiện bằng ký hiệu.
- Thiết kế cơ chế chấm điểm từng lần ký (Sign Score), gợi ý theo mức và chọn ký hiệu ôn tập dựa trên lịch sử học của người chơi.
- Đánh giá độ chính xác của mô hình, hiệu năng của hệ thống và trải nghiệm người học.

**3. Đối tượng và phạm vi nghiên cứu**

- *Đối tượng:* ngôn ngữ ký hiệu Mỹ (ASL), gồm bảng chữ cái đánh vần bằng tay và các từ đơn lẻ; các kỹ thuật nhận diện ký hiệu dựa trên landmark; các nguyên tắc thiết kế trò chơi giáo dục.
- *Phạm vi:* trò chơi chạy trên máy tính Windows có webcam, xử lý hoàn toàn cục bộ (không cần Internet); nhận diện ký hiệu đơn lẻ (không nhận diện câu liên tục); nội dung chơi gồm Chương 0 và Chương 1 (8 nhiệm vụ M01–M08).

**4. Phương pháp nghiên cứu**

- *Nghiên cứu tài liệu:* tìm hiểu đặc điểm của ASL, các bộ dữ liệu công khai, các kiến trúc mô hình nhận diện ký hiệu, lý thuyết về phản hồi và ôn tập giãn cách.
- *Thực nghiệm:* huấn luyện và so sánh nhiều kiến trúc (CNN, LSTM, CNN+LSTM, Conv1D + Transformer); đánh giá trên tập người ký chưa từng xuất hiện khi huấn luyện; chạy thử ablation để đo đóng góp của từng cải tiến.
- *Phát triển phần mềm:* phát triển lặp theo từng tính năng, có kiểm thử tự động (pytest cho máy chủ Python, Unity Test Framework cho mã C#) và thử nghiệm thủ công trước webcam.
- *Thử nghiệm người dùng:* đo kết quả học bằng bài kiểm tra trước, ngay sau và một thời gian sau khi chơi; khảo sát trải nghiệm bằng bảng hỏi.

**5. Bố cục của báo cáo**

Ngoài phần Mở đầu và Kết luận, báo cáo gồm 4 chương:

- **Chương 1** trình bày bài toán, tổng quan về ASL, game hoá trong giáo dục, nhận diện ngôn ngữ ký hiệu, cơ sở lý thuyết học tập và giải pháp đề xuất.
- **Chương 2** giới thiệu các kỹ thuật và công nghệ sử dụng: MediaPipe, các framework học sâu, ONNX, Unity và cách giao tiếp giữa Python với Unity.
- **Chương 3** trình bày thiết kế hệ thống: kiến trúc, dữ liệu, mô hình AI, gameplay, hệ thống học, cấu trúc mã nguồn và giao diện.
- **Chương 4** trình bày quá trình triển khai và kết quả thử nghiệm.

## **CHƯƠNG 1: BÀI TOÁN XÂY DỰNG TRÒ CHƠI HỌC NGÔN NGỮ KÝ HIỆU TÍCH HỢP AI**

### 1.1. Giới thiệu chung

#### 1.1.1. Đặt vấn đề

Theo Báo cáo Thế giới về Thính lực của Tổ chức Y tế Thế giới (WHO) năm 2021, hơn 5% dân số thế giới, tức khoảng 430 triệu người, bị mất thính lực ở mức cần phục hồi chức năng; con số này được dự báo vượt 700 triệu người vào năm 2050 [1]. Với nhiều người Điếc, ngôn ngữ ký hiệu là ngôn ngữ thứ nhất, là công cụ tư duy và giao tiếp tự nhiên nhất. Tuy nhiên giao tiếp chỉ diễn ra được khi cả hai phía cùng hiểu một ngôn ngữ. Khi người nghe xung quanh không biết ký hiệu, người Điếc phải phụ thuộc vào phiên dịch viên, chữ viết hoặc đọc khẩu hình, vốn chậm và dễ hiểu sai.

Người nghe muốn học ngôn ngữ ký hiệu hiện gặp ba khó khăn chính:

1. **Thiếu phản hồi.** Ký hiệu là ngôn ngữ thị giác – vận động. Người học cần biết hình tay, vị trí và chuyển động của mình đã đúng chưa, nhưng video hay sách chỉ cho thấy mẫu, không nhận xét được người học.
2. **Thiếu cơ hội sử dụng.** Từ vựng chỉ được nhớ lâu khi được dùng lại trong nhiều ngữ cảnh. Người tự học hiếm khi có môi trường để dùng ký hiệu vừa học.
3. **Khó duy trì động lực.** Việc luyện lặp lại nhiều lần một ký hiệu dễ gây nhàm chán; người học bỏ dở giữa chừng.

Bài toán đặt ra là xây dựng một công cụ học có thể: (i) nhận diện ký hiệu người học thực hiện trước webcam thông thường; (ii) chấm điểm và phản hồi ngay sau mỗi lần ký; (iii) tạo ra nhiều tình huống để người học dùng lại ký hiệu; và (iv) giữ động lực học thông qua cơ chế trò chơi. Trò chơi SignQuest của đồ án được xây dựng để giải quyết bài toán này.

#### 1.1.2. Ngôn ngữ ký hiệu Mỹ (ASL)

Ngôn ngữ ký hiệu Mỹ (American Sign Language – ASL) là ngôn ngữ tự nhiên được cộng đồng người Điếc ở Hoa Kỳ và một phần Canada sử dụng. ASL có ngữ pháp và từ vựng riêng, không phải là tiếng Anh được "dịch" sang cử chỉ. Về lịch sử, ASL chịu ảnh hưởng lớn từ Ngôn ngữ ký hiệu Pháp, khi trường học dành cho người Điếc đầu tiên tại Mỹ được thành lập ở Hartford năm 1817.

Năm 1960, William Stokoe lần đầu chứng minh ASL là một ngôn ngữ có cấu trúc, với các ký hiệu được tạo thành từ những đơn vị nhỏ hơn [2]. Các nghiên cứu sau đó thống nhất rằng một ký hiệu được mô tả bằng năm tham số:

| Tham số | Mô tả | Ví dụ |
|---|---|---|
| Hình tay (handshape) | Hình dạng các ngón tay | Nắm tay, bàn tay phẳng, chữ L |
| Vị trí (location) | Nơi tay đặt so với cơ thể | Trán, cằm, ngực, khoảng trống trước người |
| Chuyển động (movement) | Hướng và kiểu di chuyển của tay | Đưa ra trước, vẽ vòng, gõ hai lần |
| Hướng lòng bàn tay (palm orientation) | Lòng bàn tay hướng về đâu | Hướng vào người, hướng xuống |
| Biểu cảm phi thủ công (non-manual markers) | Nét mặt, chuyển động đầu, khẩu hình | Nhướn mày khi hỏi, lắc đầu khi phủ định |

*Bảng 1.1. Các tham số cấu thành một ký hiệu ASL*

Ba tham số đầu (hình tay, vị trí, chuyển động) được trò chơi dùng trực tiếp để mô tả cách ký và làm nội dung gợi ý (mục 3.5.2).

Ngoài từ vựng, ASL có **bảng chữ cái ngón tay** (fingerspelling) gồm 26 chữ cái, thực hiện bằng một tay, dùng để đánh vần tên riêng hoặc những từ chưa có ký hiệu. Trong 26 chữ, 24 chữ là **ký hiệu tĩnh** (chỉ cần giữ một hình tay), còn J và Z là ký hiệu có chuyển động (vẽ chữ trong không khí). Một số nhóm chữ có hình tay rất giống nhau, chỉ khác vị trí ngón cái, ví dụ A, S, T, E, M, N; đây là nhóm dễ nhầm nhất với cả người học lẫn mô hình nhận diện.

Đồ án chọn ASL thay vì Ngôn ngữ ký hiệu Việt Nam (VSL) vì lý do dữ liệu: ASL có nhiều bộ dữ liệu công khai, quy mô lớn, thu từ hàng chục người ký khác nhau (ASL Alphabet, WLASL, GISLR, ASL Citizen), trong khi VSL chưa có bộ dữ liệu công khai đủ lớn để huấn luyện mô hình nhận diện từ. Kiến trúc của trò chơi được thiết kế tách biệt khỏi bộ ký hiệu cụ thể (mục 3.1), nên có thể chuyển sang VSL khi có dữ liệu.

#### 1.1.3. Các ứng dụng học ngôn ngữ ký hiệu hiện có

Nhóm khảo sát một số ứng dụng và dự án tiêu biểu, chia thành bốn nhóm:

| Nhóm | Ví dụ | Hình thức học | Phản hồi việc ký của người học |
|---|---|---|---|
| Từ điển video | Handspeak, SignASL, các ứng dụng từ điển ASL | Tra cứu, xem video mẫu | Không có |
| Khoá học trên điện thoại | Lingvano, The ASL App, SignSchool | Bài học video, câu hỏi trắc nghiệm, theo dõi tiến độ | Chủ yếu kiểm tra khả năng *nhận ra* ký hiệu qua trắc nghiệm; một số ứng dụng mới thử nghiệm phản hồi bằng camera |
| Trò chơi có nhận diện | PopSign AI (Georgia Tech và Google) [29], SignTown (Google, ngôn ngữ ký hiệu Nhật Bản) [30] | Trò chơi ngắn: ký đúng để bắn bóng, để đi tiếp | Có, bằng mô hình nhận diện |
| Dịch tự động | Hand Talk | Chuyển văn bản/giọng nói thành ký hiệu qua nhân vật 3D | Không (chiều dịch ngược lại) |

*Bảng 1.2. Một số ứng dụng học ngôn ngữ ký hiệu tiêu biểu*

Qua khảo sát, nhóm rút ra một số nhận xét:

- Đa số ứng dụng là học thụ động: người học xem và chọn đáp án. Trắc nghiệm chỉ đo khả năng *hiểu* ký hiệu của người khác (kỹ năng tiếp nhận), không đo khả năng *tự ký* (kỹ năng sản sinh).
- Các trò chơi có nhận diện như PopSign AI cho thấy hướng đi khả thi: dùng camera để người chơi ký thật. Tuy nhiên vòng chơi thường ngắn, ký hiệu được dùng như một "nút bấm" để ghi điểm; trò chơi ít ghi nhớ lịch sử từng ký hiệu của người chơi để quyết định nội dung ôn tập.
- Chưa có nhiều sản phẩm kết hợp một thế giới chơi có cốt truyện với vòng học hoàn chỉnh: học mới, luyện, dùng trong tình huống, nhận phản hồi, rồi ôn lại đúng những ký hiệu còn yếu.

Đồ án hướng tới khoảng trống này: một trò chơi phiêu lưu trong đó ký hiệu vừa là hành động của trò chơi, vừa là dữ liệu để AI đánh giá và lên lịch ôn tập.

### 1.2. Game hoá trong giáo dục

#### 1.2.1. Khái niệm

**Game hoá** (gamification) được Deterding và cộng sự định nghĩa là "việc sử dụng các yếu tố thiết kế trò chơi trong bối cảnh không phải trò chơi" [3]. Cần phân biệt game hoá với hai khái niệm gần nó:

- **Game hoá:** thêm yếu tố trò chơi (điểm, huy hiệu, cấp độ, bảng xếp hạng, chuỗi ngày học…) vào một hoạt động vốn không phải trò chơi, ví dụ một khoá học trực tuyến.
- **Học tập dựa trên trò chơi** (game-based learning): người học học thông qua việc chơi một trò chơi hoàn chỉnh.
- **Trò chơi nghiêm túc** (serious game): trò chơi được thiết kế với mục đích chính không phải giải trí, như đào tạo, giáo dục, mô phỏng.

SignQuest thuộc nhóm học tập dựa trên trò chơi, đồng thời dùng nhiều yếu tố game hoá (EXP, cấp độ, huy chương thông thạo, phần thưởng).

Về mặt lý thuyết, tác động của trò chơi tới động lực thường được giải thích qua **thuyết tự quyết** (Self-Determination Theory) của Ryan và Deci [4]: động lực nội tại hình thành khi ba nhu cầu tâm lý được đáp ứng, gồm *tự chủ* (được lựa chọn), *năng lực* (thấy mình tiến bộ) và *kết nối* (gắn với người khác hoặc một câu chuyện). Một trò chơi tốt đáp ứng cả ba: người chơi tự chọn đường đi, nhận phản hồi về tiến bộ qua điểm số và huy chương, và gắn với nhân vật trong cốt truyện.

Habgood và Ainsworth chỉ ra rằng trò chơi giáo dục hiệu quả nhất khi có **tích hợp nội tại** (intrinsic integration), tức là hành động học chính là hành động chơi, thay vì trò chơi chỉ là phần thưởng gắn sau bài tập [6]. Nguyên tắc này là cơ sở của thiết kế SignQuest: người chơi không làm bài tập rồi mới được chơi, mà mỗi đòn đánh, mỗi lần mở rương đều là một lần ký.

#### 1.2.2. Xu hướng và ứng dụng

Game hoá đã trở thành xu hướng phổ biến trong giáo dục. Duolingo là ví dụ điển hình trong học ngoại ngữ, với điểm kinh nghiệm, chuỗi ngày học liên tục, giải đấu hằng tuần và bài học ngắn. Kahoot, Quizizz đưa yếu tố thi đua vào lớp học; Minecraft Education dùng thế giới mở để dạy lập trình, khoa học.

Về hiệu quả, phân tích tổng hợp của Sailer và Homner trên các nghiên cứu thực nghiệm cho thấy game hoá có tác động tích cực, ở mức nhỏ đến trung bình, lên kết quả nhận thức, động lực và hành vi học tập [5]. Nghiên cứu này cũng lưu ý hiệu quả phụ thuộc vào cách thiết kế: chỉ gắn điểm và huy hiệu một cách hời hợt thì tác động không bền.

Một xu hướng khác là các trò chơi dùng **chuyển động cơ thể làm đầu vào** (camera, cảm biến), từ các trò chơi vận động trên Kinect đến các ứng dụng luyện tập thể dục, khiêu vũ dùng webcam. Khi các mô hình ước lượng tư thế chạy được trên máy tính thông thường, việc dùng chính cơ thể người học làm bộ điều khiển trở nên khả thi. Với ngôn ngữ ký hiệu, nơi kỹ năng cần rèn chính là chuyển động của tay, hướng này đặc biệt phù hợp.

### 1.3. Nhận diện ngôn ngữ ký hiệu

#### 1.3.1. Tổng quan bài toán nhận diện ngôn ngữ ký hiệu

Nhận diện ngôn ngữ ký hiệu (Sign Language Recognition) là bài toán xác định ký hiệu mà người ký thực hiện từ dữ liệu cảm biến hoặc hình ảnh [32]. Bài toán có thể phân loại theo nhiều tiêu chí:

| Tiêu chí | Các loại | Lựa chọn của đồ án |
|---|---|---|
| Thiết bị thu | Găng tay cảm biến; camera độ sâu (Kinect); camera RGB thông thường | Webcam RGB thông thường |
| Loại ký hiệu | Tĩnh (một hình tay); động (chuỗi chuyển động) | Cả hai: chữ cái tĩnh, từ động |
| Quy mô bài toán | Ký hiệu đơn lẻ (isolated); ký hiệu liên tục / dịch câu (continuous) | Ký hiệu đơn lẻ |
| Đầu vào mô hình | Ảnh/video thô; điểm mốc (landmark) | Landmark |

*Bảng 1.3. Phân loại bài toán nhận diện ngôn ngữ ký hiệu*

Các thách thức chính của bài toán gồm:

- **Khác biệt giữa người ký:** cùng một ký hiệu, mỗi người có tốc độ, biên độ, tay thuận khác nhau. Mô hình đạt độ chính xác cao trên người ký đã thấy có thể giảm mạnh trên người mới.
- **Điều kiện ghi hình:** ánh sáng, nền, quần áo, khoảng cách tới camera.
- **Ký hiệu giống nhau:** nhiều cặp chỉ khác chi tiết nhỏ (A/T, HOT/SHHH cùng vùng miệng).
- **Khoảng cách miền dữ liệu:** dữ liệu huấn luyện thường quay bằng điện thoại hoặc trong studio, khác với webcam của người dùng.
- **Xác định ranh giới ký hiệu:** với ký hiệu động, hệ thống phải tự biết khi nào người ký bắt đầu và kết thúc một ký hiệu.
- **Đầu vào không phải ký hiệu:** người dùng có thể làm động tác vu vơ; hệ thống cần biết từ chối thay vì luôn gán một nhãn.

#### 1.3.2. Trích xuất đặc trưng tư thế bằng landmark

Thay vì đưa thẳng ảnh vào mô hình, hướng tiếp cận dựa trên **landmark** dùng một mô hình ước lượng tư thế để lấy toạ độ các điểm mốc trên bàn tay, cơ thể và khuôn mặt, rồi nhận diện ký hiệu từ chuỗi toạ độ đó. Các công cụ phổ biến gồm OpenPose [33] và MediaPipe [15]. MediaPipe Hands trả về 21 điểm mốc cho mỗi bàn tay (cổ tay và 4 khớp của mỗi ngón), mỗi điểm có toạ độ (x, y, z) [16]; MediaPipe Holistic trả về đồng thời 33 điểm tư thế cơ thể, 468 điểm khuôn mặt và 21 điểm cho mỗi tay.

Ưu điểm của cách tiếp cận này:

- **Giảm chiều dữ liệu:** một khung hình 640×480 điểm ảnh được thu gọn còn vài trăm số, nên mô hình nhỏ, huấn luyện nhanh, chạy được trên CPU.
- **Bất biến với ngoại cảnh:** màu da, quần áo, phông nền không còn ảnh hưởng trực tiếp tới mô hình.
- **Dễ chuẩn hoá:** có thể dịch gốc toạ độ về cổ tay hoặc trung điểm hai vai và chia theo kích thước bàn tay/vai, giúp mô hình không phụ thuộc vị trí và khoảng cách của người ký với camera.
- **Bảo vệ quyền riêng tư:** hệ thống chỉ cần lưu toạ độ, không cần lưu ảnh người dùng.

Nhược điểm là độ chính xác phụ thuộc vào mô hình ước lượng tư thế: khi bàn tay bị che, mờ do chuyển động nhanh, hoặc ở góc khó, landmark có thể sai hoặc không phát hiện được. Một phần thông tin chi tiết của ảnh (ví dụ ngón tay chạm nhau) cũng bị mất.

#### 1.3.3. Mô hình học sâu cho ký hiệu tĩnh và ký hiệu chuyển động

**Ký hiệu tĩnh.** Với chữ cái, đầu vào là một khung hình, tức một bộ 21 × 3 toạ độ. Bài toán trở thành phân loại một vector đặc trưng. Có thể dùng mạng truyền thẳng nhiều lớp (MLP), mạng tích chập một chiều (Conv1D) coi 21 điểm như một chuỗi, hoặc LSTM [24]. Vì không cần mô hình hoá thời gian, mô hình nhỏ đã đạt độ chính xác cao; phần khó nằm ở khâu hậu xử lý: chỉ chốt kết quả khi người dùng giữ hình tay ổn định trong một khoảng thời gian.

**Ký hiệu chuyển động.** Với từ, đầu vào là chuỗi T khung hình, mỗi khung là một vector đặc trưng. Các kiến trúc thường dùng:

- **Mạng hồi quy (RNN/LSTM):** xử lý tuần tự từng khung, phù hợp chuỗi ngắn, nhưng huấn luyện chậm và khó học phụ thuộc xa.
- **Tích chập thời gian (Temporal Conv1D):** trượt bộ lọc theo trục thời gian để bắt các mẫu chuyển động cục bộ; tích chập theo chiều sâu (depthwise) giúp giảm số tham số.
- **Transformer:** dùng cơ chế tự chú ý (self-attention) để mỗi khung "nhìn" toàn bộ chuỗi [21], bắt được quan hệ giữa phần đầu và phần cuối của ký hiệu.

Trong cuộc thi Google – Isolated Sign Language Recognition trên Kaggle năm 2023 [19], các giải pháp dẫn đầu đều dùng landmark làm đầu vào và kết hợp tích chập một chiều với Transformer. Đồ án kế thừa hướng kiến trúc này cho mô hình từ (mục 3.3.2).

Ngoài độ chính xác phân loại, một mô hình dùng trong ứng dụng thực tế còn cần:

- **Lớp "không phải ký hiệu nào"** để từ chối đầu vào ngoài tập từ vựng.
- **Hiệu chỉnh xác suất** (calibration) để xác suất đầu ra phản ánh đúng độ tin cậy. Phương pháp temperature scaling [23] chia logits cho một tham số T tối ưu trên tập kiểm định, đơn giản mà hiệu quả.
- **Xác minh thay vì phân loại:** trong trò chơi, hệ thống thường biết trước người chơi *cần* ký gì. Bài toán "người chơi có ký đúng X không?" trên một tập ứng viên nhỏ dễ hơn nhiều so với "người chơi ký gì trong 101 lớp?". Đồ án khai thác đặc điểm này ở mục 3.3.4.

### 1.4. Cơ sở lý thuyết học tập

#### 1.4.1. Luyện tập có phản hồi và gợi ý giảm dần

**Phản hồi** là một trong những yếu tố ảnh hưởng mạnh nhất tới kết quả học tập. Theo tổng hợp của Hattie và Timperley [7], phản hồi hiệu quả khi nó trả lời được ba câu hỏi: *Mục tiêu là gì? Mình đang ở đâu so với mục tiêu? Bước tiếp theo là gì?* Phản hồi cần cụ thể, gắn với nhiệm vụ và đến kịp thời. Với kỹ năng vận động như ký hiệu, phản hồi ngay sau mỗi lần thực hiện giúp người học sửa lỗi trước khi thói quen sai hình thành.

**Giàn giáo** (scaffolding), khái niệm do Wood, Bruner và Ross đưa ra [8], là sự hỗ trợ tạm thời giúp người học hoàn thành nhiệm vụ vượt quá khả năng hiện tại. Trong mô hình *học nghề nhận thức* (cognitive apprenticeship) của Collins, Brown và Newman [9], giàn giáo đi kèm bước **giảm dần** (fading): hỗ trợ được rút bớt khi người học tiến bộ, cho tới khi họ tự làm được.

Hiệu ứng **luyện truy xuất** (testing effect) bổ sung cho nguyên tắc trên: việc tự nhớ lại thông tin (làm bài kiểm tra) giúp ghi nhớ lâu hơn so với chỉ xem lại tài liệu [10]. Với ký hiệu, "tự nhớ lại" nghĩa là ký mà không xem video mẫu.

Áp dụng vào SignQuest:

- Mỗi lần ký đều có điểm số và câu phản hồi ngay dưới camera.
- Khi người chơi ký sai, gợi ý tăng dần theo ba mức: hình tay → vị trí và chuyển động (kèm video mẫu) → mẹo phân biệt với ký hiệu hay nhầm.
- Phần "Kiểm tra nhanh" ở Trạm Luyện Tập ẩn video và gợi ý, buộc người chơi tự nhớ lại.

#### 1.4.2. Ôn tập dựa trên lịch sử học

Ebbinghaus [11] mô tả **đường cong quên**: lượng thông tin nhớ được giảm nhanh theo thời gian nếu không ôn lại. **Hiệu ứng giãn cách** (spacing effect) cho thấy ôn tập phân bố qua nhiều buổi hiệu quả hơn học dồn một lần; phân tích tổng hợp của Cepeda và cộng sự trên hàng trăm thí nghiệm khẳng định hiệu ứng này ổn định [12]. Các hệ thống như hộp thẻ Leitner [13] hay thuật toán SM-2 (dùng trong Anki) hiện thực hoá ý tưởng bằng cách đưa thẻ nhớ sai về lịch ôn dày hơn, thẻ nhớ tốt về lịch thưa hơn.

Bên cạnh đó, nghiên cứu về **học xen kẽ** (interleaving) của Kornell và Bjork [14] cho thấy trộn các mục dễ nhầm với nhau khi luyện giúp người học phân biệt chúng tốt hơn so với luyện từng mục riêng rẽ.

Áp dụng vào SignQuest: trò chơi lưu lịch sử từng ký hiệu (số lần thử, số lần đúng, 10 lần gần nhất, ký hiệu hay bị nhầm thành, ngày luyện gần nhất). Từ dữ liệu này, một bộ luật đơn giản và minh bạch quyết định ký hiệu nào xuất hiện tiếp theo trong trận đánh, trong rương ôn và ở Trạm Luyện Tập: ưu tiên ký hiệu *đến hạn* (chưa luyện từ ngày chơi trước), rồi ký hiệu *yếu* (độ chính xác thấp hoặc vừa sai), rồi mới đến ký hiệu mới. Các cặp dễ nhầm (A/T, O/C) được dùng có chủ đích trong những thử thách riêng.

### 1.5. Đề xuất giải pháp

#### 1.5.1. Ý tưởng chính trò chơi

SignQuest là trò chơi **phiêu lưu nhập vai nhẹ, góc nhìn từ trên xuống** (top-down 2D), lấy cảm hứng từ thể loại phiêu lưu khám phá cổ điển. Người chơi vào vai Pim, hoàng tử út không nghe không nói của Vương quốc Thanh Âm, nơi phép thuật sinh ra từ ký hiệu tay. Người chơi di chuyển bằng bàn phím, còn **mọi tương tác chính đều thực hiện bằng ký hiệu ASL trước webcam**: chào hỏi và trả lời NPC, ra đòn đánh quái, mở rương, mở cổng, lưu tiến trình.

Ba ý tưởng thiết kế cốt lõi:

1. **Ký hiệu là chìa khoá.** Thế giới mở dần: cổng sang vùng mới bị khoá bằng ký hiệu của nhiệm vụ chính. Học thêm ký hiệu nghĩa là đi được xa hơn, nên việc học trở thành động lực khám phá.
2. **Học ngay trước khi dùng.** Khi trò chơi cần một ký hiệu người chơi chưa biết, màn học ký hiệu mới mở ra tại chỗ (video mẫu, mô tả cách ký, ký đúng 3 lần), rồi người chơi quay lại tình huống và dùng ngay.
3. **Vòng học khép kín.** Mỗi ký hiệu đi qua chuỗi *Học → Luyện → Dùng → AI đánh giá → Phản hồi → Ôn lại* (Hình 1.1).

```
        ┌──────────┐     ┌──────────┐     ┌──────────┐
        │   Học    │ ──► │  Luyện   │ ──► │   Dùng   │
        │ (video,  │     │ (Trạm,   │     │ (NPC,    │
        │ ký 3 lần)│     │  Sổ)     │     │ quái,    │
        └──────────┘     └──────────┘     │ rương)   │
             ▲                            └────┬─────┘
             │                                 ▼
        ┌──────────┐     ┌──────────┐     ┌──────────┐
        │  Ôn lại  │ ◄── │ Phản hồi │ ◄── │ AI đánh  │
        │ (SignQueue│    │ (gợi ý   │     │ giá (Sign│
        │ chọn)    │     │ theo mức)│     │  Score)  │
        └──────────┘     └──────────┘     └──────────┘
```

*Hình 1.1. Vòng học của SignQuest*

#### 1.5.2. Vai trò của AI trong vòng học

AI trong SignQuest không chỉ nhận diện ký hiệu mà đảm nhận ba vai trò:

| Vai trò | Mô tả | Thể hiện trong trò chơi |
|---|---|---|
| **Đầu vào điều khiển** | Ký hiệu thay cho nút bấm | Thẻ lựa chọn trả lời NPC, đòn đánh, khoá rương, cổng |
| **Người đánh giá** | Chấm mỗi lần ký thành Sign Score 0–100 từ độ tin cậy của mô hình, độ ổn định của tay và tốc độ ký | Điểm quyết định sức mạnh đòn đánh (Tịt đòn / Thường / Mạnh / Perfect) |
| **Nguồn dữ liệu học** | Mỗi lần ký được ghi thành một dòng log; lịch sử này quyết định ký hiệu được ôn tiếp theo | Ký hiệu đến hạn, hay sai, hay nhầm tự quay lại trong trận đánh, rương ôn, Trạm Luyện Tập |

*Bảng 1.4. Ba vai trò của AI trong SignQuest*

Log học đồng thời là một **ma trận nhầm lẫn thực tế**: ghi lại người chơi thật ký ký hiệu nào bị mô hình nhận thành ký hiệu nào. Người chơi cũng có thể bấm "Model nhận sai?" để đánh dấu mẫu cần xem lại, phục vụ việc cải thiện mô hình về sau.

#### 1.5.3. Phạm vi đồ án

| Hạng mục | Trong phạm vi | Ngoài phạm vi |
|---|---|---|
| Ngôn ngữ | ASL | VSL và các ngôn ngữ ký hiệu khác |
| Nhận diện | 26 chữ cái (khung hình đơn), 100 từ + lớp NONE (theo đoạn) | Câu ký liên tục, dịch ký hiệu sang văn bản |
| Nền tảng | Máy tính Windows có webcam, chạy cục bộ, không cần Internet | Điện thoại, trình duyệt, máy chủ đám mây |
| Nội dung chơi | Chương 0–1: 5 vùng, 8 nhiệm vụ chính (M01–M08), các việc phụ | Chương 2 trở đi, boss, cửa hàng, chơi nhiều người |
| Bộ ký hiệu dùng trong nội dung | Lớp lõi: 6 từ (HELLO, YES, NO, OPEN, THANK-YOU, STUCK) và 12 chữ cái (A, B, C, E, F, H, I, L, N, O, P, T); lớp mở rộng bật/tắt được | Toàn bộ 100 từ trong nội dung cốt truyện |
| Đánh giá | Độ chính xác mô hình trên tập người ký mới; hiệu năng; thử nghiệm với nhóm người học nhỏ | Nghiên cứu dài hạn, quy mô lớn |

*Bảng 1.5. Phạm vi đồ án*

### 1.6. Kết chương

Chương 1 đã trình bày bài toán học ngôn ngữ ký hiệu khi thiếu phản hồi và thiếu động lực, tổng quan về ASL và các ứng dụng hiện có. Từ cơ sở lý thuyết về game hoá (tích hợp nội tại, thuyết tự quyết), về nhận diện ký hiệu dựa trên landmark, và về học tập (phản hồi, giàn giáo giảm dần, ôn tập giãn cách), nhóm đề xuất trò chơi SignQuest, trong đó AI đóng ba vai trò: đầu vào điều khiển, người đánh giá và nguồn dữ liệu cho việc ôn tập. Chương 2 sẽ giới thiệu các công nghệ được dùng để hiện thực giải pháp này.

## **CHƯƠNG 2: CÁC KỸ THUẬT VÀ CÔNG NGHỆ SỬ DỤNG**

Hệ thống SignQuest gồm hai phần chạy trên cùng một máy: **máy chủ nhận diện** viết bằng Python (trích xuất landmark và chạy mô hình) và **trò chơi** viết bằng Unity/C#. Chương này trình bày các công nghệ của từng phần và cách hai phần giao tiếp với nhau.

### 2.1. Python và các thư viện học máy

Python là ngôn ngữ chính cho toàn bộ phần AI: tiền xử lý dữ liệu, huấn luyện, đánh giá mô hình và máy chủ nhận diện chạy cùng trò chơi. Đồ án dùng Python 3.12 (môi trường Miniconda) cho huấn luyện và Python 3.11 cho máy chủ nhận diện. Các thư viện nền tảng gồm:

| Thư viện | Phiên bản | Vai trò |
|---|---|---|
| NumPy | 1.26.4 | Xử lý mảng toạ độ landmark, tính đặc trưng |
| OpenCV | 4.10 | Đọc ảnh/video, giải mã JPEG nhận từ Unity |
| pandas, pyarrow | 2.2, 17 | Đọc dữ liệu landmark dạng Parquet (GISLR) |
| scikit-learn | 1.5 | Chia tập dữ liệu (theo lớp, theo người ký), tính chỉ số đánh giá |
| Matplotlib, Seaborn | 3.9, 0.13 | Vẽ learning curve, confusion matrix, biểu đồ so sánh |
| websockets | 14–17 | Máy chủ WebSocket giao tiếp với Unity |
| pytest | — | Kiểm thử tự động máy chủ nhận diện |
| PyInstaller | — | Đóng gói máy chủ thành tệp thực thi kèm theo trò chơi |

*Bảng 2.1. Các thư viện Python chính*

#### 2.1.1. MediaPipe

MediaPipe là framework mã nguồn mở của Google để xây dựng các đường ống xử lý cảm nhận (perception pipeline) trên ảnh và video [15]. MediaPipe cung cấp sẵn các "giải pháp" đã huấn luyện, chạy thời gian thực trên CPU. Đồ án dùng MediaPipe phiên bản 0.10.14 với hai giải pháp:

- **MediaPipe Hands** [16] dùng cho chế độ chữ cái. Đường ống gồm hai bước: mô hình phát hiện lòng bàn tay (palm detector) tìm vùng chứa tay, sau đó mô hình landmark dự đoán 21 điểm mốc trong vùng đó (Hình 2.1). Mỗi điểm có toạ độ x, y chuẩn hoá theo kích thước ảnh trong khoảng [0, 1] và z là độ sâu tương đối so với cổ tay. Kết quả kèm nhãn tay trái/phải (handedness).
- **MediaPipe Holistic** [31] dùng cho chế độ từ. Holistic chạy đồng thời các mô hình tư thế cơ thể (33 điểm), khuôn mặt (468 điểm) và hai bàn tay (21 điểm mỗi tay). Từ kết quả này, đồ án chọn ra 104 điểm cần thiết cho nhận diện từ (mục 3.2.3).

```
   8   12  16  20          0  : cổ tay (WRIST)
   |   |   |   |           1–4 : ngón cái (CMC → TIP)
   7   11  15  19          5–8 : ngón trỏ (MCP → TIP)
   |   |   |   |           9–12: ngón giữa
   6   10  14  18          13–16: ngón áp út
   |   |   |   |           17–20: ngón út
 4 5 — 9 — 13— 17
  \ \          /
   3 \        /            Khoảng cách 0 → 9 (cổ tay → gốc ngón giữa)
    2 \      /             được dùng làm thước đo kích thước bàn tay
     1 \    /
        0
```

*Hình 2.1. 21 điểm mốc bàn tay của MediaPipe Hands [16]*

Trên Windows, gói MediaPipe cho Python chỉ chạy trên CPU. Đây là phần tốn thời gian nhất của toàn bộ đường ống nhận diện (khoảng 55–85 ms mỗi khung hình với Holistic, xem mục 4.3.3), nên nhiều quyết định tối ưu trong đồ án xoay quanh việc giảm tải cho bước này.

#### 2.1.2. Framework học sâu

Đồ án dùng hai framework học sâu ở hai giai đoạn:

- **Keras 3** (backend PyTorch) và **TensorFlow 2.16** cho mô hình chữ cái và các phiên bản đầu của mô hình từ (v2, v3). Keras cho phép định nghĩa nhanh các kiến trúc tuần tự (CNN, LSTM, CNN+LSTM) để so sánh, kèm các callback như EarlyStopping, ModelCheckpoint.
- **PyTorch 2.6** (CUDA 12.4) cho mô hình từ phiên bản cuối (Words v4). PyTorch linh hoạt hơn khi cần các khối tuỳ biến (tích chập theo chiều sâu có mặt nạ, khối Transformer, cơ chế chú ý kênh ECA), vòng huấn luyện hai giai đoạn, huấn luyện độ chính xác hỗn hợp (AMP fp16) và bộ lấy mẫu cân bằng lớp.

Mô hình được huấn luyện trên GPU NVIDIA GeForce GTX 1660 Ti (6 GB VRAM). Các kỹ thuật tối ưu được dùng gồm bộ tối ưu Adam/AdamW [34], lịch học OneCycle và cosine decay, label smoothing, dropout, gradient clipping và early stopping.

#### 2.1.3. ONNX

ONNX (Open Neural Network Exchange) là định dạng mở để biểu diễn mô hình học máy, cho phép huấn luyện bằng một framework và chạy suy luận bằng một runtime khác [25]. **ONNX Runtime** là runtime suy luận hiệu năng cao, hỗ trợ CPU và GPU.

Trong đồ án, cả hai mô hình được xuất sang ONNX và máy chủ nhận diện chỉ dùng ONNX Runtime 1.30.0, không cần cài Keras, TensorFlow hay PyTorch khi chạy. Lựa chọn này mang lại ba lợi ích, được đo trên bản đóng gói thực tế (mục 4.1.4):

| Chỉ số | Khi chạy bằng Keras/PyTorch | Khi chạy bằng ONNX Runtime |
|---|---|---|
| Dung lượng máy chủ đóng gói | 941 MB, 4.064 tệp | 397 MB, 392 tệp |
| Thời gian nạp thư viện (tệp thực thi, lần đầu / các lần sau) | 13,1 s / ~5,5 s | 5,3 s / 1,5 s |
| Thời gian nạp thư viện trong bản build trò chơi | 21,6 s | 6,8 s |

*Bảng 2.2. Lợi ích của việc chuyển sang ONNX Runtime*

Mô hình từ được xuất với **trục thời gian động** (T thay đổi theo độ dài đoạn ký) ở opset 17. Tính đúng đắn của bản xuất được kiểm tra bằng kiểm thử so khớp: đầu ra ONNX và đầu ra của mô hình gốc trên cùng dữ liệu phải gần như trùng nhau (mục 4.1.4).

### 2.2. Unity Engine

#### 2.2.1. Giới thiệu về Unity Engine

Unity là game engine đa nền tảng, lập trình bằng C#, được dùng rộng rãi cho cả trò chơi 2D và 3D [26]. Đồ án dùng **Unity 6 (6000.3.7f1)** với đường ống kết xuất **URP 2D**. Những đặc điểm của Unity được khai thác trong đồ án:

- **Mô hình thành phần (component):** mỗi đối tượng trong cảnh (GameObject) được ghép từ các component; logic trò chơi viết thành các lớp `MonoBehaviour`. Ví dụ, một NPC trên bản đồ chỉ cần gắn component `NpcSpot` và trỏ tới một tệp hội thoại.
- **ScriptableObject:** tài nguyên dữ liệu do lập trình viên định nghĩa, chỉnh trong Inspector. Toàn bộ nội dung của SignQuest (định nghĩa ký hiệu, nhiệm vụ, hội thoại, vùng) là ScriptableObject, giúp người làm nội dung thêm hoặc sửa mà không cần viết code.
- **Nạp cảnh cộng dồn (additive scene loading):** trò chơi ghép ba cảnh lúc chạy (hệ thống, bản đồ, nội dung), giúp các thành viên làm việc song song mà không xung đột tệp.
- **Lập trình Editor:** các công cụ trong menu `Tools/SignQuest/...` tự sinh prefab giao diện, sinh cảnh, đồng bộ danh mục ký hiệu từ nhãn mô hình và kiểm tra lỗi nội dung.
- **WebCamTexture:** đọc khung hình webcam trực tiếp trong Unity; **VideoPlayer** phát video ký hiệu mẫu.
- **Unity Test Framework (NUnit):** kiểm thử EditMode cho các lớp logic thuần C#.

Các package chính của Unity được dùng:

| Package | Phiên bản | Vai trò |
|---|---|---|
| Universal Render Pipeline | 17.3.0 | Kết xuất 2D, ánh sáng 2D |
| 2D Feature (Tilemap, Sprite, Animation) | 2.0.2 | Vẽ bản đồ, hoạt ảnh nhân vật |
| Input System | 1.18.0 | Nhận phím di chuyển, phím tương tác |
| Cinemachine | 3.1.7 | Camera bám theo nhân vật |
| UGUI + TextMeshPro | 2.0.0 | Giao diện, hiển thị chữ tiếng Việt |
| Newtonsoft JSON | 3.2.2 | Đọc thông điệp JSON từ máy chủ nhận diện |
| Test Framework | 1.6.0 | Kiểm thử tự động |

*Bảng 2.3. Các package Unity chính*

#### 2.2.2. Tilemap và bộ tài nguyên Tiny Swords

**Tilemap** là hệ thống của Unity để xây dựng bản đồ 2D từ các ô (tile) xếp trên lưới. Một bản đồ gồm nhiều lớp Tilemap chồng lên nhau, mỗi lớp có thứ tự vẽ (sorting order) và collider riêng. Tilemap hỗ trợ **Rule Tile** (tự chọn mảnh viền, góc dựa trên ô xung quanh) và **Animated Tile** (ô có hoạt ảnh, như bọt sóng).

**Tiny Swords** là bộ tài nguyên pixel art miễn phí của tác giả Pixel Frog [27], gồm địa hình (nước, đất thấp, đất cao, vách đá, cầu thang), công trình (lâu đài, tháp, nhà, trại lính, tu viện), vật trang trí (cây, bụi, đá) và nhân vật. Bản đồ của SignQuest được dựng từ bộ tài nguyên này với cấu trúc lớp như sau:

| Lớp | Nội dung |
|---|---|
| `Water_BG` | Nước nền |
| `L0_Ground` | Đất tầng thấp |
| `Water_Foam` | Bọt sóng quanh bờ (Animated Tile) |
| `L1_Shadow` | Bóng đổ của tầng cao |
| `L1_Ground`, `L1_Cliff` | Đất tầng cao và vách đá |
| Cầu thang, vật thể | Cầu thang nối hai tầng; cây, nhà, công trình sắp xếp trước/sau theo trục Y |

*Bảng 2.4. Cấu trúc lớp của bản đồ*

Để nhân vật đi đúng tầng, mỗi tầng có collider riêng; khi nhân vật đi qua cầu thang, trình quản lý tầng (`ElevationManager`, `ElevationTrigger`) bật/tắt collider tương ứng. Bản đồ được sinh tự động một phần bằng công cụ Editor do nhóm viết (`TinySwordsMapGenerator`, `TinySwordsMapPopulator`), sau đó chỉnh tay.

Nhân vật Pim, NPC và quái goblin dùng bộ tài nguyên **Hero Editor 4D** (Fantasy Heroes, Fantasy Goblins), cho phép ghép nhân vật từ nhiều bộ phận và có sẵn hoạt ảnh bốn hướng.

#### 2.2.3. Các thư viện bổ trợ trong Unity

| Thư viện | Vai trò trong đồ án |
|---|---|
| DOTween (Demigiant) | Tween cho hiệu ứng giao diện (hiện/ẩn popup, thanh điểm) |
| UniTask | Lập trình bất đồng bộ (async/await) không cấp phát bộ nhớ thừa |
| Text Animator (Febucci) | Hiệu ứng chữ chạy trong hội thoại |
| Odin Inspector (Sirenix) | Mở rộng giao diện Inspector cho dữ liệu nội dung |
| In-game Debug Console | Xem log ngay trong bản build khi thử nghiệm |

*Bảng 2.5. Các thư viện bổ trợ trong Unity*

### 2.3. Giao tiếp giữa Python và Unity

MediaPipe không có bản C# chính thức cho Unity, còn các mô hình được huấn luyện và kiểm chứng trong Python. Nhóm đã cân nhắc ba phương án:

| Phương án | Mô tả | Nhận xét | Kết quả |
|---|---|---|---|
| 1. Chạy toàn bộ trong Unity | Viết lại tiền xử lý bằng C#, chạy mô hình bằng runtime suy luận của Unity, dùng plugin MediaPipe bên thứ ba | Phải viết lại và kiểm chứng lại toàn bộ đặc trưng (808 chiều); plugin bên thứ ba phức tạp | Loại |
| 2. Script Python giữ webcam, gửi kết quả qua UDP | Giống script thử nghiệm ban đầu của mô hình từ | Unity không hiển thị được hình camera trong giao diện (hai tiến trình tranh webcam) | Loại |
| 3. **Unity giữ webcam, gửi ảnh cho máy chủ Python qua WebSocket** | Unity đọc webcam, hiển thị trong giao diện, nén JPEG và gửi sang máy chủ cục bộ; máy chủ trả kết quả JSON | Thêm độ trễ truyền dữ liệu (nhỏ, vì cùng máy); dùng lại nguyên mã Python đã kiểm chứng | **Được chọn** |

*Bảng 2.6. Các phương án tích hợp mô hình vào Unity*

**Kênh truyền.** Máy chủ chỉ lắng nghe trên địa chỉ `127.0.0.1` (không mở ra mạng ngoài). Unity gửi khung hình dưới dạng thông điệp nhị phân (ảnh JPEG chất lượng 75, độ phân giải yêu cầu 640×480) và lệnh dưới dạng JSON văn bản. Máy chủ trả mọi kết quả dưới dạng JSON.

| Thông điệp | Chiều | Nội dung |
|---|---|---|
| `hello` | Máy chủ → Unity | Phiên bản giao thức (2), danh sách nhãn của hai mô hình, thông tin hiệu chỉnh của mô hình từ (nhãn NONE, ngưỡng từng từ, danh sách từ hay nhầm, độ dài đoạn tối đa) |
| `set_mode` | Unity → Máy chủ | Chuyển chế độ `alphabet` / `words` |
| Khung hình (nhị phân) | Unity → Máy chủ | Một ảnh JPEG |
| `result` | Máy chủ → Unity | Nhãn và độ tin cậy, có tay hay không, toạ độ landmark để vẽ lên camera; với chế độ từ thêm trạng thái đang ghi đoạn và kết quả chấm đoạn (logits, top 3, số khung, cờ chấm sớm, mã đoạn) |
| `error` | Máy chủ → Unity | Thông báo lỗi |

*Bảng 2.7. Các thông điệp của giao thức nhận diện*

**Khởi động và quản lý tiến trình.** Lớp `AslServerLauncher` trong Unity tự khởi động máy chủ với tham số cổng và mã tiến trình cha (`--port N --parent-pid P`). Có ba chế độ khởi động:

- *PythonScript:* chạy `python -m asl_server.server` từ mã nguồn, chỉ dùng trong Editor để phát triển nhanh.
- *BundledExe:* chạy tệp thực thi do PyInstaller đóng gói; bản build trò chơi luôn dùng chế độ này, nên người chơi không cần cài Python.
- *External:* kết nối tới một máy chủ đang chạy sẵn, dùng khi gỡ lỗi.

Máy chủ in các dòng trạng thái khi khởi động (`Importing libraries…` → `Loading models…` → `Warming up detectors…` → `ASL_SERVER_READY port=N`); Unity đọc các dòng này để hiển thị tiến trình cho người chơi và chỉ kết nối khi nhận được dòng `READY`. Máy chủ có cơ chế **watchdog**: định kỳ kiểm tra tiến trình cha, tự thoát khi trò chơi đóng, tránh tiến trình mồ côi.

**Đường ống gửi nhận.** Để không lãng phí thời gian chờ, Unity cho phép tối đa 2 khung hình "đang bay" (đã gửi nhưng chưa có kết quả), nhờ đó máy chủ luôn có sẵn khung tiếp theo để xử lý. Mỗi khung camera chỉ được gửi đúng một lần; nếu không, máy chủ sẽ nhận các ảnh trùng lặp và bộ cắt đoạn của mô hình từ sẽ hiểu nhầm là người ký đang đứng yên.

```
 Unity (C#)                                         Máy chủ ASL (Python)
 ┌───────────────────────────┐   WebSocket         ┌────────────────────────────┐
 │ WebcamFeed                │   127.0.0.1         │ Giải mã JPEG (OpenCV)      │
 │  WebCamTexture → JPEG ────┼──── nhị phân ─────► │ MediaPipe Hands / Holistic │
 │                           │                     │ Đặc trưng → ONNX Runtime   │
 │ AslRecognizer             │ ◄──── JSON ─────────┼ Bộ cắt đoạn (chế độ từ)    │
 │  → SignInputService       │                     │                            │
 │  → các màn chơi           │ ── set_mode (JSON) ►│                            │
 └───────────────────────────┘                     └────────────────────────────┘
        ▲  khởi động tiến trình, đọc dòng READY, watchdog theo PID cha  │
        └────────────────────────────────────────────────────────────────┘
```

*Hình 2.2. Giao tiếp giữa Unity và máy chủ nhận diện*

### 2.4. Các công cụ hỗ trợ khác

| Công cụ | Mục đích |
|---|---|
| Git, GitHub | Quản lý mã nguồn, làm việc nhóm theo nhánh |
| Visual Studio Code, JetBrains Rider | Soạn thảo mã C# và Python |
| Miniconda | Quản lý môi trường Python tách biệt cho huấn luyện |
| CUDA 12.4 | Tăng tốc huấn luyện trên GPU |
| PyInstaller | Đóng gói máy chủ nhận diện thành thư mục thực thi (onedir) |
| pytest | Kiểm thử máy chủ nhận diện, kiểm thử so khớp ONNX với mô hình gốc |
| Unity Test Framework | Kiểm thử EditMode cho logic nhận diện, chấm điểm, tiến trình học, nhiệm vụ |
| Kaggle | Nguồn bộ dữ liệu ASL Alphabet và GISLR |
| Công cụ dựng mockup HTML | Thiết kế bố cục 9 màn hình trên khung 1280×720 trước khi dựng trong Unity |
| Trợ lý lập trình AI | Hỗ trợ viết mã, viết kiểm thử, rà soát và viết tài liệu kỹ thuật |

*Bảng 2.8. Các công cụ hỗ trợ*

### 2.5. Kết chương

Chương 2 đã giới thiệu các công nghệ chính: MediaPipe để trích xuất landmark, Keras/TensorFlow và PyTorch để huấn luyện, ONNX Runtime để suy luận gọn nhẹ; Unity với Tilemap, bộ tài nguyên Tiny Swords và Hero Editor 4D để xây dựng trò chơi. Hai phần giao tiếp qua WebSocket cục bộ, trong đó Unity giữ webcam và máy chủ Python lo phần nhận diện. Chương 3 sẽ trình bày thiết kế chi tiết của hệ thống dựa trên các công nghệ này.

## **CHƯƠNG 3: THIẾT KẾ HỆ THỐNG**

### 3.1. Kiến trúc tổng thể

Hệ thống được thiết kế theo nguyên tắc **tách lớp một chiều**: lớp AI không biết gì về trò chơi, lớp giao diện không biết nội dung cốt truyện, và nội dung (ký hiệu, nhiệm vụ, hội thoại) là dữ liệu chứ không nằm trong code. Hình 3.1 thể hiện các thành phần chính.

```
┌──────────────────────────────── Máy tính người chơi (Windows) ─────────────────────────────────┐
│                                                                                                 │
│  ┌──────────── Máy chủ ASL (Python, tiến trình riêng) ───────────┐                              │
│  │ server.py (WebSocket 127.0.0.1, watchdog)                      │                              │
│  │ engine.py: AslSession ─► MediaPipe Hands ─► alphabet_cnn.onnx  │                              │
│  │                      └─► MediaPipe Holistic ─► GameSegmenter   │                              │
│  │                                   └─► 808 đặc trưng ─► 6 SignNet ONNX (ensemble)           │
│  └──────────────────────────────▲─────────────────────────────────┘                              │
│                     JPEG │      │ JSON                                                           │
│  ┌─────────────────── Trò chơi Unity ───┼──────────────────────────────────────────────────────┐ │
│  │ ASL.Runtime         AslRecognizer, WebcamFeed, AslServerLauncher, AslWordVerifier           │ │
│  │        ▲                                                                                    │ │
│  │ SignQuest.Gameplay  ISignBook, khoá input khi popup mở                                      │ │
│  │        ▲                                                                                    │ │
│  │ SignQuest.UI        SignInputService, bộ theo dõi lượt ký, SignScorer, các màn hình popup   │ │
│  │        ▲                                                                                    │ │
│  │ SignQuest.Game      Flows, PlayerProgress, SignQueue, QuestLog, điểm tương tác, LearningLog │ │
│  │        ▲                                                                                    │ │
│  │ SignQuest.Game.Editor  đồng bộ danh mục ký hiệu, sinh cảnh, kiểm tra nội dung               │ │
│  └─────────────────────────────────────────────────────────────────────────────────────────────┘ │
│        Dữ liệu: SignCatalog + nội dung (ScriptableObject) · save.json · learning_log.jsonl      │
└─────────────────────────────────────────────────────────────────────────────────────────────────┘
```

*Hình 3.1. Kiến trúc tổng thể của SignQuest*

Mã nguồn Unity được chia thành các assembly (tệp `.asmdef`), mỗi assembly chỉ được tham chiếu tới assembly ở tầng dưới:

| Assembly | Thư mục | Trách nhiệm |
|---|---|---|
| `ASL.Runtime` | `Assets/_GAME/ASLRecognition/` | Webcam, khởi động máy chủ, giao thức, xác minh từ. Dùng lại được cho dự án khác |
| `SignQuest.Gameplay` | `Assets/_GAME/Gameplay/` | Giao diện chung tối thiểu giữa giao diện và trò chơi (sổ ký hiệu, khoá điều khiển) |
| `SignQuest.UI` | `Assets/_GAME/UI/` | Toàn bộ màn hình, dịch vụ nhận input ký hiệu, chấm điểm |
| `SignQuest.Game` | `Assets/_GAME/Game/` | Khung trò chơi: luồng popup, tiến trình học, nhiệm vụ, điểm tương tác, lưu trữ |
| `SignQuest.Game.Editor` | `Assets/_GAME/Game/Editor/` | Công cụ Editor: đồng bộ danh mục, sinh cảnh nội dung, kiểm tra nội dung |

*Bảng 3.1. Các assembly của trò chơi*

Lúc chạy, trò chơi ghép ba cảnh: `Game.unity` (hệ thống, giao diện, prefab nhận input ký hiệu), `Map.unity` (bản đồ, nạp cộng dồn) và `Chapter01_Content.unity` (các điểm tương tác của Chương 0–1, nạp cộng dồn). Người dựng bản đồ và người đặt nội dung làm việc trên hai tệp khác nhau nên không xung đột khi hợp nhất mã.

Ba quyết định kiến trúc quan trọng:

1. **Unity giữ webcam** (mục 2.3), nên hình camera và landmark được vẽ ngay trong giao diện trò chơi.
2. **Hướng dữ liệu (data-driven):** logic trò chơi không bao giờ gọi tên một ký hiệu cụ thể trong code. Ký hiệu chỉ xuất hiện trong tài nguyên nội dung. Khi mô hình được huấn luyện lại với từ mới, chỉ cần đồng bộ danh mục và thêm nội dung, không sửa lõi trò chơi.
3. **Màn chơi không gọi popup trực tiếp:** mỗi điểm tương tác gọi một *flow* (ví dụ `EncounterFlow.Run(request)`); flow lo việc mở popup, yêu cầu ký hiệu, chấm điểm và ghi tiến trình. Nhờ vậy rương, cửa rune và cổng dùng chung một luồng.

### 3.2. Thiết kế dữ liệu và bộ ký hiệu

#### 3.2.1. Khảo sát và lựa chọn bộ dữ liệu

| Bộ dữ liệu | Quy mô | Đặc điểm | Sử dụng |
|---|---|---|---|
| ASL Alphabet (Kaggle) [20] | 87.000 ảnh, 29 lớp (A–Z, `del`, `nothing`, `space`) | Ảnh tĩnh 200×200, nền đồng nhất, ít người ký | Huấn luyện mô hình chữ cái |
| GISLR (Google, Kaggle) [19] | 94.477 chuỗi landmark, 250 ký hiệu, 21 người ký | Landmark MediaPipe Holistic trích sẵn, quay bằng điện thoại cầm tay, phần lớn ký một tay | Huấn luyện trước (Stage A) và tinh chỉnh mô hình từ |
| ASL Citizen [18] | Khoảng 83 nghìn video, 2.731 ký hiệu, 52 người ký | Quay bằng webcam, do cộng đồng người Điếc đóng góp; chia sẵn train/val/test theo người ký | Tinh chỉnh (Stage B) và **tập kiểm tra chính** (người ký mới, đúng miền webcam) |
| WLASL [17] | 2.000 từ, khoảng 21 nghìn video | Video thu thập từ Internet, chất lượng không đồng đều | Khảo sát, không dùng |
| PopSign | — | Phiên bản 2.1 không còn tải được tại thời điểm làm đồ án | Không dùng |

*Bảng 3.2. Các bộ dữ liệu được khảo sát*

Với mô hình từ, quyết định quan trọng nhất là **đánh giá trên người ký chưa từng thấy**. Phiên bản v3 của mô hình từ đạt 79,68% trên tập kiểm định chia ngẫu nhiên, nhưng khi đo lại trên video webcam của người ký mới (ASL Citizen) chỉ còn khoảng 36–41% (mục 4.1.3). Vì vậy ở phiên bản v4, dữ liệu được chia theo người ký (GroupKFold), và ASL Citizen test (2.127 clip của 11 người ký) chỉ được dùng để báo cáo kết quả cuối.

Lưu ý về giấy phép: ASL Citizen chỉ cho phép sử dụng phi thương mại, cho mục đích nghiên cứu; điều này phù hợp với phạm vi đồ án.

#### 3.2.2. Lựa chọn bộ ký hiệu

**Bộ ký hiệu của mô hình** gồm 26 chữ cái và 100 từ. 100 từ được chọn theo tài liệu thiết kế trò chơi (GDD v1.2), chia hai tầng: 31 từ *cốt truyện* (story) cần cho các tình huống chính và 69 từ *mở rộng* (extra). Tiêu chí chọn từ:

1. Từ thay được thao tác trong trò chơi (chào, đồng ý, từ chối, mở, cảm ơn, xin giúp).
2. Có đủ dữ liệu trong GISLR (khoảng 150–220 clip huấn luyện mỗi từ) và, nếu được, có video webcam trong ASL Citizen.
3. Gắn được với chủ đề của thế giới chơi (gia đình, đồ ăn, con vật, thiên nhiên, phương tiện, đồ vật).

Mô hình có thêm lớp **NONE** ("không phải từ nào trong 100 từ"), huấn luyện bằng các ký hiệu khác trong dữ liệu, để từ chối động tác ngoài từ vựng.

**Bộ ký hiệu dùng trong nội dung Chương 0–1** được chia thành hai lớp để buổi chơi không phụ thuộc vào những từ chưa ổn định trên máy thật:

| Lớp | Ký hiệu | Cách dùng |
|---|---|---|
| Lõi (bắt buộc) | 6 từ: HELLO, YES, NO, OPEN, THANK-YOU, STUCK. 12 chữ: A, B, C, E, F, H, I, L, N, O, P, T | Luôn dùng |
| Mở rộng (tuỳ chọn) | HUNGRY, GOODBYE, WE, PLEASE, POLICE, FATHER, BROTHER, STORY, HOT, SHHH, READ, MOTHER | Chỉ bật từ nào đạt ngưỡng khi kiểm tra trên đúng máy, đúng phòng; mỗi nội dung dùng từ mở rộng đều có ký hiệu lõi thay thế |

*Bảng 3.3. Hai lớp ký hiệu trong nội dung*

**Thứ tự dạy** tuân theo ba nguyên tắc: (1) từ nào trò chơi dùng nhiều nhất thì dạy sớm nhất (HELLO, THANK-YOU); (2) không dạy liền nhau hai ký hiệu cùng nhóm dễ nhầm; (3) mỗi ký hiệu được dạy ngay trước lần đầu cần dùng, rồi gặp lại ở ít nhất ba nơi khác nhau. Chữ cái được dạy theo ba đợt, từ hình tay khác biệt rõ tới nhóm dễ nhầm:

| Đợt | Chữ | Dạy ở | Lý do |
|---|---|---|---|
| 1 | B, C, L, I | Học Viện (M05) | Bốn hình tay khác hẳn nhau (bàn tay phẳng, cong, chữ L, ngón út), tạo đà cho người mới |
| 2 | O, F, H, P | Khi đánh goblin (M07), Rương Chữ | O dạy sau C để tạo cặp O/C có kiểm soát; F, H, P khó hơn một bậc |
| 3 | A, E, T, N | Trạm Luyện Tập, Hầm D1 (M08) | Cả bốn là nắm tay, chỉ khác vị trí ngón cái; dạy cuối và luyện theo cặp A/T |

*Bảng 3.4. Thứ tự dạy chữ cái*

**Danh mục ký hiệu trong trò chơi.** Mỗi ký hiệu là một tài nguyên `SignDefinition` gồm: ký hiệu (glyph), loại (chữ/từ), nghĩa tiếng Việt, mô tả hình tay – vị trí – chuyển động, tối đa ba câu gợi ý, danh sách ký hiệu dễ nhầm kèm mẹo phân biệt, tầng (lõi/mở rộng), cờ `EnabledInGame` và cờ `ModelSupported`. Video mẫu (128 video: 28 cho chữ cái, 100 cho từ) được tra qua thư viện `SignVideoLibrary`. Công cụ `Tools/SignQuest/Sync Sign Catalog` đọc tệp nhãn của hai mô hình, tạo định nghĩa cho nhãn mới, đánh dấu nhãn đã bị bỏ, và liệt kê các ký hiệu còn thiếu video, mô tả hoặc nghĩa. Một ký hiệu chỉ được trò chơi chọn khi *dùng được*: có định nghĩa, được mô hình hỗ trợ và đang bật.

#### 3.2.3. Tiền xử lý và trích xuất đặc trưng

**Mô hình chữ cái.** Mỗi ảnh được đưa qua MediaPipe Hands để lấy 21 điểm (x, y, z). Toạ độ được chuẩn hoá theo hai bước:

$$\mathbf{p}'_i = \frac{\mathbf{p}_i - \mathbf{p}_0}{\lVert \mathbf{p}_9 - \mathbf{p}_0 \rVert}, \quad i = 0..20$$

trong đó $\mathbf{p}_0$ là cổ tay và $\mathbf{p}_9$ là gốc ngón giữa. Phép dịch đưa cổ tay về gốc toạ độ; phép chia làm đặc trưng không phụ thuộc kích thước tay và khoảng cách tới camera. Với dữ liệu huấn luyện, mỗi mẫu được thêm một bản lật ngang ($x \to -x$) để mô hình nhận được cả tay trái; khi chạy thật, nếu MediaPipe báo tay trái thì toạ độ được lật lại cho khớp với dữ liệu tay phải. Khi không phát hiện tay, máy chủ trả ngay nhãn `nothing` mà không chạy mô hình.

**Mô hình từ.** Từ kết quả Holistic, đồ án chọn **104 điểm**: 42 điểm của hai bàn tay, 7 điểm tư thế cơ thể (vai, khuỷu, cổ tay…), 40 điểm môi và 15 điểm khuôn mặt (trán, mũi, cằm…). Các điểm môi và mặt giúp phân biệt những ký hiệu thực hiện ở vùng mặt (HOT, SHHH, MOTHER, THANK-YOU). Chuỗi toạ độ (T × 104 × 3) được tiền xử lý như sau:

1. **Chuẩn hoá tay thuận:** nếu tay trái xuất hiện nhiều frame hơn tay phải, lật toàn bộ toạ độ và hoán vị điểm trái/phải, để tay thuận luôn nằm ở khối "tay phải".
2. Cắt các frame đầu và cuối không có tay; nội suy tuyến tính các khoảng mất tay ngắn (≤ 3 frame).
3. Nếu chuỗi dài hơn 64 frame thì lấy mẫu đều về 64 frame; ngắn hơn thì giữ nguyên và dùng mặt nạ (mask).
4. **Chuẩn hoá theo thân người:** lấy tâm $c$ là trung vị (theo thời gian) của trung điểm hai vai, thang đo $s$ là trung vị khoảng cách hai vai; mọi điểm được biến đổi $G = (xy - c)/s$. Khác với chữ cái, bước này không chuẩn hoá theo cổ tay để giữ lại thông tin *vị trí* ký so với cơ thể.
5. Tính các nhóm đặc trưng ở Bảng 3.5, rồi thay giá trị thiếu (NaN) bằng 0.

| Nhóm | Mô tả | Số chiều |
|---|---|---|
| G | Toạ độ xy đã chuẩn hoá của 104 điểm | 208 |
| HZ | Độ sâu z của 42 điểm tay, chia cho $s$ | 42 |
| HL | Hình dạng tay cục bộ: mỗi tay trừ cổ tay, chia cho khoảng cách lớn nhất trong tay đó (xyz) | 126 |
| D | Khoảng cách từ đầu ngón trỏ và đầu ngón cái của tay thuận tới cằm, miệng, trán, mũi, trung điểm vai, cổ tay tay kia | 12 |
| V | Vận tốc: hiệu G giữa hai frame liên tiếp | 208 |
| A | Gia tốc: hiệu bậc hai của G | 208 |
| M | Mặt nạ hiện diện mỗi frame: tay trái, tay phải, thân, mặt | 4 |
| **Tổng** | | **808** |

*Bảng 3.5. Đặc trưng mỗi frame của mô hình từ*

**Tăng cường dữ liệu** chỉ áp dụng khi huấn luyện, trên toạ độ trước khi tính các đặc trưng phái sinh (V, A, D):

| Kỹ thuật | Tham số | Xác suất |
|---|---|---|
| Phóng to/thu nhỏ đều | 0,8–1,2 | 0,8 |
| Co giãn riêng trục x | 0,75–1,35 | 0,5 |
| Xoay | ±15° | 0,5 |
| Biến dạng trượt (shear) | ±0,15 | 0,3 |
| Dịch chuyển | ±0,1 | 0,5 |
| Đổi tốc độ (lấy mẫu lại theo thời gian) | 0,7–1,3 lần | 0,7 |
| Cắt ngẫu nhiên đầu/cuối | 0–15% mỗi phía | 0,5 |
| Bỏ ngẫu nhiên frame | 5–15% | 0,3 |
| Che một ngón hoặc cả tay phụ | 1 nhóm | 0,2 |
| Nhiễu Gauss | σ = 0,01 | 0,5 |

*Bảng 3.6. Các kỹ thuật tăng cường dữ liệu cho mô hình từ*

Không dùng lật trái/phải làm tăng cường vì bước 1 đã đưa mọi mẫu về cùng tay thuận.

### 3.3. Thiết kế mô hình AI

#### 3.3.1. Mô hình nhận diện chữ cái

Nhóm so sánh ba kiến trúc trên cùng đầu vào 21 × 3: CNN một chiều, LSTM và CNN+LSTM. Kết quả (mục 4.1.2) cho thấy ba mô hình có độ chính xác gần như nhau (99,1–99,6%), trong đó CNN đạt cao nhất và huấn luyện nhanh nhất, nên được chọn. Kiến trúc CNN coi 21 điểm như một chuỗi, các bộ lọc tích chập học quan hệ giữa các khớp kề nhau trên ngón tay:

| Lớp | Cấu hình | Đầu ra | Số tham số |
|---|---|---|---|
| Input | 21 điểm × 3 toạ độ | 21 × 3 | 0 |
| Conv1D | 64 bộ lọc, kernel 3, ReLU, padding same | 21 × 64 | 640 |
| MaxPooling1D | kích thước 2 | 10 × 64 | 0 |
| Conv1D | 128 bộ lọc, kernel 3, ReLU, padding same | 10 × 128 | 24.704 |
| Flatten | | 1.280 | 0 |
| Dense | 128, ReLU | 128 | 163.968 |
| Dropout | 0,3 | 128 | 0 |
| Dense | 29, Softmax | 29 | 3.741 |
| **Tổng** | | | **193.053** |

*Bảng 3.7. Kiến trúc mô hình chữ cái (CNN)*

Mô hình rất nhỏ (tệp ONNX 758 KB) và chạy trên mỗi khung hình. Bản thân mô hình chỉ trả nhãn và độ tin cậy của từng khung; để biến dòng dự đoán này thành **một lượt ký** có kết quả rõ ràng, trò chơi dùng bộ theo dõi `LetterAttemptTracker` với các luật sau:

- Một khung chỉ được tính khi độ tin cậy ≥ 0,8 và nhãn không thuộc nhóm bỏ qua (`nothing`, `del`, `space`).
- **Đúng:** giữ đúng chữ mục tiêu liên tục 0,4 giây.
- **Sai:** giữ một chữ khác liên tục 0,8 giây (lâu hơn ngưỡng đúng, để không phạt khi tay đang chuyển giữa các hình).
- **Không chắc:** tay ở trong khung 3 giây mà không giữ được chữ nào.
- Cho phép 1 khung nhiễu xen giữa mà không làm đứt lượt giữ.
- Sau một lượt đúng hoặc sai, chữ đó bị "khoá" cho tới khi người chơi hạ tay hoặc đổi hình tay, để giữ nguyên tay không sinh ra nhiều lượt.

#### 3.3.2. Mô hình nhận diện từ

Mô hình từ, gọi là **SignNet**, kết hợp tích chập một chiều theo chiều sâu với Transformer, theo hướng của các giải pháp dẫn đầu cuộc thi GISLR. Đầu vào là chuỗi T ≤ 64 frame, mỗi frame 808 đặc trưng, kèm mặt nạ đánh dấu frame hợp lệ.

```
 x (T × 808), mask (T)
        │
  Linear 808→192 + LayerNorm                       (stem)
        │
  ┌─────┴──────────────── lặp 2 lần ───────────────────┐
  │  ConvBlock × 3                                      │
  │   Linear 192→384, SiLU                              │
  │   Conv1D theo chiều sâu, kernel 17 (theo thời gian) │
  │   BatchNorm, SiLU, ECA (chú ý kênh)                 │
  │   Linear 384→192, Dropout, cộng tắt (residual)      │
  │  TransformerBlock × 1                               │
  │   LayerNorm → Multi-head self-attention (4 đầu)     │
  │   LayerNorm → FFN 192→384→192 (SiLU), residual      │
  └─────┬───────────────────────────────────────────────┘
        │
  LayerNorm → trung bình có mặt nạ theo thời gian → Dropout
        │
  Linear 192→101  → logits (100 từ + NONE)
```

*Hình 3.2. Kiến trúc SignNet*

Các thành phần chính:

- **Khối tích chập (ConvBlock):** mở rộng kênh gấp đôi, tích chập theo chiều sâu với kernel 17 trên trục thời gian để bắt các mẫu chuyển động ngắn (khoảng nửa giây ở 30 fps), sau đó dùng cơ chế **ECA** (Efficient Channel Attention) [22] để đánh trọng số các kênh đặc trưng. Kết nối tắt giúp huấn luyện ổn định.
- **Khối Transformer:** tự chú ý nhiều đầu [21] với mặt nạ, cho phép mỗi frame liên hệ với toàn bộ đoạn ký.
- **Gộp theo thời gian:** lấy trung bình các frame hợp lệ, nên mô hình nhận được đoạn ký có độ dài bất kỳ.

Mỗi mô hình có khoảng **1,73 triệu tham số** (6,84 MB ONNX). Mô hình cuối là **ensemble 6 SignNet**: hai bộ khởi tạo huấn luyện trước khác nhau, mỗi bộ ba seed tinh chỉnh. Logits của 6 mô hình được lấy trung bình rồi chia cho **nhiệt độ T = 0,755** (temperature scaling [23]) để xác suất sát với độ tin cậy thực tế. Quá trình huấn luyện gồm hai giai đoạn, trình bày ở mục 4.1.3.

#### 3.3.3. Phân đoạn ký hiệu

Mô hình từ cần một *đoạn* chứa đúng một ký hiệu. Khi chơi, người chơi không bấm nút bắt đầu/kết thúc, nên máy chủ tự cắt đoạn bằng bộ phân đoạn (segmenter) là một máy trạng thái hai trạng thái:

```
              cổ tay cao hơn đường giữa vai–hông
              liên tục 3 frame
   ┌────────┐ ─────────────────────────────────► ┌──────────┐
   │  IDLE  │                                    │  ACTIVE  │ ghi frame
   └────────┘ ◄───────────────────────────────── └──────────┘
        phát đoạn khi gặp một trong các điều kiện:
        • mất tay 6 frame liên tiếp
        • tay gần như đứng yên 10 frame (tổng vận tốc < ngưỡng)
        • tay hạ xuống dưới đường giữa vai–hông 3 frame (luật bổ sung cho trò chơi)
        • đủ 64 frame
        (đoạn ngắn hơn 10 frame bị bỏ)
```

*Hình 3.3. Máy trạng thái phân đoạn ký hiệu*

Bộ phân đoạn gốc đi kèm mô hình được dùng nguyên vẹn; đồ án mở rộng thành lớp `GameSegmenter` với ba cải tiến phục vụ trò chơi:

1. **Kết thúc khi hạ tay.** Ở lần thử đầu, nhiều đoạn kéo dài tới 64 frame vì người chơi hạ tay nhưng tay vẫn còn trong khung hình, buộc họ ký lặp lại nhiều lần. Luật "hạ tay dưới đường giữa vai và hông 3 frame" giúp kết thúc đoạn ngay khi người chơi ký xong.
2. **Chấm sớm.** Khi đoạn đang ghi đã có từ 10 frame và có đủ chuyển động, cứ mỗi 4 frame máy chủ chấm thử các frame đã ghi và gửi kết quả kèm cờ `partial`. Nếu kết quả sớm đã đủ chắc chắn, trò chơi chấp nhận ngay mà không chờ người chơi hạ tay, giảm độ trễ cảm nhận.
3. **Thích ứng theo tốc độ khung hình.** Các ngưỡng đếm frame được thiết lập cho khoảng 20 fps. Trên máy chậm (ví dụ 10 fps), một ký hiệu ngắn 0,7 giây chỉ có 7 frame và sẽ bị bỏ. Máy chủ đo fps thực tế và co giãn các ngưỡng theo tỉ lệ fps/20 (có giá trị tối thiểu), áp dụng khi đang ở trạng thái IDLE. Độ dài tối đa 64 frame giữ nguyên vì là kích thước đầu vào của mô hình.

#### 3.3.4. Xác minh ký hiệu theo mục tiêu

Trong hầu hết tình huống, trò chơi biết trước người chơi *cần* ký gì: quái yêu cầu chữ B, rương yêu cầu OPEN, NPC chờ YES hoặc NO. Vì vậy thay vì hỏi "đây là từ nào trong 101 lớp?", trò chơi hỏi "đây có phải từ X không?". Luật xác minh `AslWordVerifier.Verify(target)`:

1. Từ mục tiêu phải nằm trong **top 3** logits trên toàn bộ 101 lớp.
2. Tính xác suất softmax chỉ trên **tập ứng viên** gồm từ mục tiêu, các từ hay bị nhầm với nó (`confusers`, lấy từ ma trận nhầm lẫn trên tập kiểm định) và lớp NONE.
3. Chấp nhận nếu xác suất này ≥ **ngưỡng riêng của từ** đó. Ngưỡng mỗi từ được chọn trên tập kiểm định sao cho tỉ lệ chấp nhận sai (FAR) không quá 2%.

Thông tin hiệu chỉnh (nhiệt độ, ngưỡng, confusers) được máy chủ gửi trong thông điệp `hello`, nên Unity luôn dùng đúng hiệu chỉnh của mô hình đang chạy. Trên tập kiểm tra, cách xác minh này đạt **TAR 98,30% tại FAR 1,13%** (mục 4.3.2), cao hơn nhiều so với độ chính xác phân loại 101 lớp.

Các luật bổ sung khi chơi:

- **Chấm sớm** (`VerifyEarly`): kết quả sớm chỉ được chấp nhận khi từ mục tiêu đứng đầu trên toàn bộ các lớp với xác suất ≥ 0,8. Luật này chặt hơn luật chính vì một đoạn có thể được chấm sớm nhiều lần, và phần lớn ngưỡng đã hiệu chỉnh là thấp (chỉ cần lọt top 3 là đủ).
- **Nhiều lựa chọn** (ví dụ hội thoại YES / NO): xác minh từng lựa chọn; nếu nhiều lựa chọn cùng được chấp nhận, lựa chọn có xác suất cao nhất phải hơn lựa chọn thứ hai ít nhất 0,2, nếu không lượt ký được coi là *không chắc*.
- **Không phạt oan:** khi lớp NONE đứng đầu, lượt ký được coi là *không chắc* (Uncertain) chứ không phải *sai*. Lượt không chắc không làm tăng mức gợi ý và không bị tính là lỗi trong trận đánh.

Với chữ cái, tập lựa chọn tương tự (ví dụ phòng có hai cửa A và T) được xác minh bằng luật giữ hình tay ở mục 3.3.1 trên tập hai ứng viên.

#### 3.3.5. Sign Score

Sign Score là điểm 0–100 của mỗi lượt ký, dùng chung cho đánh quái, mở rương và luyện tập. Mục tiêu thiết kế là: kết quả đúng/sai do mô hình quyết định, còn điểm số phản ánh *chất lượng* của lượt ký. Công thức:

$$\text{Score} = \begin{cases} 60 + 40 \cdot q, & \text{nếu lượt ký đúng} \\ 59 \cdot p_{\text{target}}, & \text{nếu lượt ký sai} \end{cases}
\qquad q = 0{,}6\,c + 0{,}2\,s + 0{,}2\,v$$

Nhờ đó lượt đúng luôn đạt ít nhất 60 (qua ngưỡng), lượt sai không bao giờ đạt 60. Ba thành phần $c, s, v \in [0, 1]$ được tính khác nhau cho chữ cái và từ:

| Thành phần | Chữ cái | Từ |
|---|---|---|
| $c$ – độ tin cậy | $(\bar{p} - 0{,}8)/(1 - 0{,}8)$, với $\bar{p}$ là độ tin cậy trung bình trong lúc giữ | $(p - \theta)/(1 - \theta)$, với $p$ là xác suất xác minh, $\theta$ là ngưỡng của từ |
| $s$ – độ ổn định | $1 - \min(1, \bar{j}/0{,}05)$, với $\bar{j}$ là độ rung trung bình: dịch chuyển trung bình của 21 điểm giữa hai frame, chia cho kích thước bàn tay | Tỉ lệ frame có tay trong đoạn ký |
| $v$ – tốc độ | $1 - \text{clamp}\big((t - 1)/(4 - 1)\big)$, với $t$ là số giây từ lúc đưa tay vào khung tới lúc chốt | $1 - \text{clamp}\big((n - 20)/(64 - 20)\big)$, với $n$ là số frame của đoạn |

*Bảng 3.8. Các thành phần của Sign Score*

Điểm được chia thành bốn mức dùng chung trong toàn trò chơi:

| Mức | Điểm | Khi đánh quái | Khi mở rương |
|---|---|---|---|
| Trượt | < 60 | Tịt đòn | Vẫn khoá |
| Thường | 60–74 | 7 sát thương | Mở |
| Mạnh | 75–89 | 10 sát thương | Mở |
| Perfect | ≥ 90 | 14 sát thương | Mở (Perfect) |

*Bảng 3.9. Các mức Sign Score*

Mọi ngưỡng của việc phát hiện lượt ký và chấm điểm được gom vào một lớp cấu hình duy nhất (`SignInputTuning`) để dễ điều chỉnh sau các buổi chơi thử.

### 3.4. Thiết kế gameplay

#### 3.4.1. Đặc điểm chính

| Đặc điểm | Mô tả |
|---|---|
| Thể loại | Phiêu lưu nhập vai nhẹ, 2D góc nhìn từ trên xuống, chơi đơn |
| Điều khiển | Bàn phím để di chuyển và mở tương tác (phím E); **ký hiệu ASL trước webcam** để thực hiện tương tác |
| Thế giới | Chia vùng, mở dần: cổng sang vùng mới khoá bằng ký hiệu của nhiệm vụ chính |
| Nhiệm vụ | Nhiệm vụ chính nối tiếp nhau dạy ký hiệu mới; việc phụ (quái lang thang, rương ẩn, rương ôn, Trạm Luyện Tập) để ôn |
| Chiến đấu | **Sign Stance**: khi vào trận, thời gian trò chơi chậm lại còn 0,25 lần; mỗi đòn là một lượt ký, Sign Score quyết định sức mạnh đòn |
| Học tại chỗ | Ký hiệu chưa học được dạy ngay khi cần dùng, rồi quay lại tình huống |
| Hướng dẫn | Mũi tên chỉ đường tới mục tiêu của bước nhiệm vụ hiện tại; hướng dẫn lần đầu (coach marks) |
| Dự phòng | Phím F5/F6 ép kết quả đúng/sai, đi qua đúng luồng xử lý như khi ký thật, dùng khi camera hoặc mô hình gặp sự cố |

*Bảng 3.10. Đặc điểm chính của gameplay*

#### 3.4.2. Cốt truyện và thế giới

Ở **Vương quốc Thanh Âm**, phép thuật sinh ra từ ký hiệu tay. **Pim** là hoàng tử út, không nghe không nói, bị xếp hạng chót (50/50) trong Lễ Chọn Kế Vị. Được Bà Vú nuôi dạy và Pháp sư Lam dẫn dắt, Pim học dần các ký hiệu để giao tiếp với dân làng, vượt qua quái vật và chinh phục các hầm thử thách, chứng minh mình xứng đáng. Câu chuyện đặt người chơi vào vị trí của một người dùng ký hiệu trong thế giới mà nhiều người xung quanh không hiểu ký hiệu (cảnh M02: dân làng lắc đầu khi Pim chào), tạo sự đồng cảm với cộng đồng người Điếc.

Chương 0–1 gồm 5 vùng:

| Vùng | Chương | Lv đề nghị | Điểm đáng chú ý |
|---|---|---|---|
| Làng Khởi Đầu | 0 | 1 | Nhà Bà Vú, Trạm Luyện Tập (nhà lính), Đền Ghi Nhớ, Rương Ôn |
| Đảo Nhỏ | 0 | 1 | Rương ẩn cho người chịu khám phá |
| Bìa Làng | 0 | 2 | Goblin chặn đường, goblin lang thang quay lại mỗi ngày |
| Lâu Đài Bình Minh | 1 | 2 | Học Viện, Pháp sư Lam, Quan chủ lễ (Lễ Chọn Kế Vị) |
| Hầm D1 · Hầm Rễ Cây | 1 | 4 | Cửa rune khắc chữ F, phòng cặp dễ nhầm A/T, Ấn Đất |

*Bảng 3.11. Các vùng của Chương 0–1*

```
        [Đảo phía bắc] ── cổng rune ── [Hầm D1]              Chương 1 · M08
              │
     [Lâu Đài Bình Minh + Học Viện]                          Chương 1 · M04–M05
              │ cổng cầu
 [Bìa Làng: goblin] ── [LÀNG KHỞI ĐẦU] ── [Đảo Nhỏ: rương ẩn]
       M07              Bà Vú, Trạm, Đền                      Chương 0 · M01–M03, M06
```

*Hình 3.4. Sơ đồ các vùng và nhiệm vụ*

Tám nhiệm vụ chính:

| ID | Tên | Các bước | Ký hiệu mới |
|---|---|---|---|
| M01 | Buổi sáng ở làng | Chào Bà Vú, trả lời "Đói không?" | HELLO, YES |
| M02 | Không ai hiểu | Chào dân làng; trả lời người bán hàng | NO |
| M03 | Rương Tập Sự | Mở Rương Tập Sự bên hồ; luyện ở Trạm Luyện Tập; mở Sổ Ký Hiệu | OPEN, THANK-YOU |
| M04 | Lâu đài Bình Minh | Mở cổng lâu đài; dự Lễ Chọn Kế Vị | (dùng lại OPEN, HELLO) |
| M05 | Học Viện | Gặp Pháp sư Lam; học chữ B, C, L, I | B, C, L, I |
| M06 | Đền Ghi Nhớ | Kích hoạt Đền bằng chữ C và lưu bằng YES | (dùng lại) |
| M07 | Goblin ở bìa làng | Ra bìa làng giúp Bà Vú bị vây; đuổi hai goblin | STUCK, O |
| M08 | Hầm D1 · Thử thách thứ nhất | Vào hầm (YES); mở cửa rune (F rồi OPEN); chọn đúng cửa A hay T; nhận Ấn Đất; xem lại Sổ | F, A, T |

*Bảng 3.12. Các nhiệm vụ chính của Chương 0–1*

Nhiệm vụ là tài nguyên `QuestDefinition`; mỗi bước có câu hiển thị trên bảng theo dõi nhiệm vụ và một **mã sự kiện** hoàn thành (`talk:ba-vu`, `open:ruong-tap-su`, `defeat:goblin-1`, `learn:B`, `enter:d1`…). Các điểm tương tác và flow phát sự kiện; `QuestLog` lắng nghe, chuyển bước, cộng thưởng và cập nhật HUD. Mũi tên chỉ đường tự tìm điểm tương tác có mã sự kiện trùng với bước hiện tại, không cần lập trình riêng cho từng nhiệm vụ.

#### 3.4.3. Vòng học và luồng đánh quái, mở rương

Mỗi tương tác trong thế giới là một lần đi qua vòng học ở Hình 1.1. Luồng đánh quái được thiết kế như Hình 3.5.

```
 Người chơi lại gần goblin ──► KeyPrompt "E · Đánh goblin" ──► nhấn E
                                                                   │
                        SignQueue.PickEncounterSign() chọn ký hiệu + lý do
                                                                   │
                         ┌───────── ký hiệu đã có trong Sổ? ───────┤
                         │ chưa                                    │ rồi
                         ▼                                         ▼
              Popup Học ký hiệu mới                      Popup Encounter (Sign Stance,
              (video mẫu, cách ký, ký đúng 3 lần)        thời gian ×0,25, thanh đếm đòn quái)
                         │ học xong                                │
                         └────────────────────────────────────────►│
                                                                   ▼
                                                         Người chơi ký trước camera
                                                                   │
                                       ┌──────── kết quả lượt ký ──┼──────────────┐
                                       ▼                           ▼              ▼
                                 Đúng, Score ≥ 60            Sai                Không chắc
                                 trừ HP quái theo mức        tăng mức gợi ý     giữ nguyên gợi ý,
                                 (7 / 10 / 14)               (tối đa 3)          ký lại
                                       │
                         HP quái = 0 ? ── chưa ──► chọn ký hiệu cho đòn kế tiếp
                                       │ rồi
                                       ▼
                    Thưởng EXP, coin · ghi cờ "đã đánh bại" · phát sự kiện defeat:<id>
```

*Hình 3.5. Luồng đánh quái*

Một số quy tắc chi tiết:

- **Chọn ký hiệu:** quái có thể dùng danh sách ký hiệu cố định (phục vụ cốt truyện) hoặc để `SignQueue` chọn theo lịch sử học (mục 3.5.3). Thẻ ký hiệu hiện kèm *lý do* được chọn: "ĐẾN HẠN", "HAY NHẦM C · đúng 2/5", "CHỮ MỚI".
- **Quái phản công:** quái ra đòn theo chu kỳ (mặc định 12 giây, tính theo thời gian thực, không bị Sign Stance làm chậm), mỗi đòn trừ 10 HP của Pim, HP không xuống dưới 10. Áp lực thời gian khuyến khích người chơi ký dứt khoát.
- **Gợi ý tăng dần:** bắt đầu ở mức 1, mỗi lượt *sai* tăng một mức; lượt *không chắc* không làm tăng mức.
- **Báo mô hình nhận sai:** nút "Model nhận sai?" ghi mẫu vào log học để xem lại.

**Mở rương và cửa** dùng cùng luồng, khác ở chỗ không có đòn phản công và "HP" là số khoá cần mở. Rương có ba chế độ khoá:

| Chế độ | Ký hiệu khoá | Ví dụ |
|---|---|---|
| Cố định | Một ký hiệu do nội dung chỉ định (kèm ký hiệu thay thế) | Rương Tập Sự khoá bằng OPEN |
| Rương Chữ | Chữ cái người chơi đã chắc tay nhất | Rương thưởng thêm |
| Rương Ôn | Ký hiệu yếu nhất; hồi lại mỗi ngày chơi mới | 3 Rương Ôn ở làng |

*Bảng 3.13. Các chế độ khoá rương*

Sau khi mở, một số rương yêu cầu ký thêm THANK-YOU để nhận +5 coin, tạo thêm một ngữ cảnh dùng từ này. Cửa rune trong Hầm D1 có hai khoá (ký F rồi OPEN). Phòng cặp dễ nhầm có hai cửa A và T, chỉ cửa đúng mở; đây là nơi luyện có chủ đích cặp nhầm nặng nhất. **Cổng** giữa các vùng là vật cản (lính gác, đống đá, cổng gỗ) mở bằng ký hiệu khi đã đủ điều kiện nhiệm vụ; nếu chưa đủ, cổng hiện lời nhắc (ví dụ "Pim cần học OPEN ở chỗ Bà Vú trước đã").

**Hội thoại NPC** đặt lựa chọn trả lời dưới dạng 1–3 thẻ ký hiệu. Người chơi ký ký hiệu của lựa chọn mình muốn; trò chơi xác minh trên tập các lựa chọn đó (mục 3.3.4). Lựa chọn dùng ký hiệu chưa học sẽ mở màn học trước.

#### 3.4.4. Tiến trình và phần thưởng

| Yếu tố | Quy tắc |
|---|---|
| EXP và cấp độ | Bắt đầu Lv 1, cần 100 EXP để lên cấp; mỗi cấp sau cần thêm 50 EXP. Lên cấp hồi đầy HP |
| Học ký hiệu mới lần đầu | +15 EXP, +5 coin |
| Đánh bại quái | Mặc định +25 EXP, +5 coin |
| Mở rương | Mặc định +10 EXP, +5 coin; ký THANK-YOU sau khi mở: thêm +5 coin |
| Hoàn thành bước nhiệm vụ | EXP theo cấu hình của từng bước (ví dụ M05 +20 EXP) |
| Ôn lại ở Học Viện | **Không có thưởng**, để người chơi không lặp lại bài dễ chỉ để lấy EXP |
| Cấp độ đề nghị của vùng/hầm | Khi Lv của Pim thấp hơn Lv đề nghị, cảnh báo vàng (thiếu ít) hoặc đỏ (thiếu nhiều, phải ký YES hai lần để xác nhận vào) |
| Huy chương thông thạo | Theo số lần đúng và độ chính xác của từng ký hiệu (Bảng 3.15) |
| Mở dần thế giới | Cổng đã mở luôn mở; vùng ngoài Chương 0–1 hiện "Đường này chưa thông" |

*Bảng 3.14. Tiến trình và phần thưởng*

| Huy chương | Số lần đúng tối thiểu | Độ chính xác tối thiểu |
|---|---|---|
| Mới | Vừa học | — |
| Đồng | 5 | 60% |
| Bạc | 15 | 75% |
| Vàng | 30 | 85% |
| Kim cương | 60 | 90% |

*Bảng 3.15. Mốc thông thạo của một ký hiệu*

Huy chương thưởng cho sự *thành thạo* (đúng nhiều và đúng đều) chứ không chỉ số lần chơi, gắn phần thưởng với mục tiêu học.

### 3.5. Thiết kế hệ thống học

Hệ thống học gồm ba phần: dữ liệu tiến trình của từng ký hiệu (hiển thị trong Sổ Ký Hiệu), gợi ý theo mức khi ký sai, và bộ luật chọn ký hiệu cần ôn.

#### 3.5.1. Sổ Ký Hiệu

Mỗi ký hiệu người chơi đã gặp có một bản ghi `SignStats`:

| Trường | Ý nghĩa |
|---|---|
| `Learned`, `LearnedOrder`, `LearnedAt` | Đã học chưa, thứ tự học, thời điểm học |
| `Attempts`, `Correct`, `Accuracy` | Số lần thử, số lần đúng, độ chính xác (%) |
| `Recent` | Kết quả 10 lần gần nhất (đúng / sai / không chắc) |
| `Confusions` | Mô hình đã nhận ký hiệu này thành ký hiệu nào, bao nhiêu lần |
| `LastScore`, `LastAttemptDay` | Điểm lần gần nhất, ngày chơi của lần thử gần nhất |

*Bảng 3.16. Dữ liệu tiến trình của một ký hiệu*

Sổ Ký Hiệu (phím B) hiển thị các bản ghi này thành ba tab: **Chữ cái**, **Từ** và **Cần ôn**. Mỗi thẻ có ký hiệu, nghĩa, huy chương, độ chính xác và nhãn đỏ khi cần ôn ("HAY SAI" nếu độ chính xác dưới 70%, "NHẦM C" nếu có ký hiệu hay bị nhầm). Ký hiệu chưa học hiện thẻ "?" kèm nơi sẽ gặp. Bấm vào một thẻ mở màn luyện tập riêng cho ký hiệu đó, có 10 lượt gần nhất, tiến độ tới mốc huy chương kế tiếp và cặp hay nhầm.

Sổ vừa là công cụ tự đánh giá cho người học (biết mình yếu ở đâu), vừa là nguồn dữ liệu cho bộ chọn ký hiệu ôn tập.

#### 3.5.2. Gợi ý theo mức

Gợi ý được thiết kế theo nguyên tắc giàn giáo (mục 1.4.1): bắt đầu với hỗ trợ ít nhất và tăng dần theo số lần sai.

| Mức | Nội dung | Ví dụ (chữ T) |
|---|---|---|
| 1 | Hình tay | "Nắm tay, ngón cái kẹp giữa ngón trỏ và ngón giữa" |
| 2 | Hình tay + vị trí + chuyển động; mở video mẫu (có thể phát chậm 0,5 lần) | "… Trước ngực; giữ yên." |
| 3 | Mẹo phân biệt với ký hiệu hay nhầm | "Đừng nhầm với A: ở A ngón cái áp bên cạnh nắm tay" |

*Bảng 3.17. Ba mức gợi ý*

Nội dung gợi ý lấy từ định nghĩa ký hiệu; nếu người làm nội dung không viết riêng, trò chơi tự sinh từ các trường hình tay, vị trí, chuyển động và danh sách ký hiệu dễ nhầm. Ngược với việc tăng gợi ý khi sai, phần **Kiểm tra nhanh** ở Trạm Luyện Tập ẩn video và gợi ý (giảm dần giàn giáo), buộc người chơi tự nhớ lại.

#### 3.5.3. Chọn ký hiệu ôn tập

Mọi luật chọn ký hiệu được gom vào lớp `SignQueue`, viết bằng C# thuần (không phụ thuộc Unity) để kiểm thử được. Bộ luật là các điều kiện if/else trên dữ liệu Sổ, **không cần thêm mô hình AI** và **không dùng ngẫu nhiên**: cùng một trạng thái Sổ luôn cho cùng kết quả, giúp người chơi và giảng viên hiểu được vì sao một ký hiệu xuất hiện.

Các khái niệm:

- **Đến hạn:** ký hiệu đã được thử ít nhất một lần và lần thử gần nhất thuộc một ngày chơi trước. Ngày chơi theo ngày thực: lần mở trò chơi đầu tiên trong một ngày mới được tính là "đăng nhập mới".
- **Yếu:** độ chính xác dưới 70%, hoặc lần thử gần nhất không đúng.
- **Chắc tay nhất:** độ chính xác cao nhất, rồi số lần đúng nhiều nhất, rồi học sớm nhất.
- Chỉ ký hiệu *dùng được* (mục 3.2.2) mới được chọn.

| Hàm | Dùng cho | Thứ tự ưu tiên |
|---|---|---|
| `PickEncounterSign` | Mỗi đòn trong trận đánh | Đến hạn → yếu → ký hiệu chưa học đầu tiên trong danh sách học mới của quái (dạy tại trận) → chắc tay nhất |
| `PickChestSign` | Rương Chữ / Rương Ôn | Rương Chữ: chữ chắc tay nhất. Rương Ôn: ký hiệu cần ôn (yếu hoặc đến hạn) theo thứ tự học; nhiều rương thì xoay vòng |
| `BuildStationPlan` | Một lượt ở Trạm Luyện Tập (5 lượt ký) | 1 khởi động (chắc tay nhất) → 2 ôn điểm yếu → 2 kiểm tra nhanh (ẩn video, không gợi ý) |
| `NextNewSign` | Học Viện | Ký hiệu chưa học kế tiếp trong bộ bài theo thứ tự |

*Bảng 3.18. Các luật chọn ký hiệu*

Ví dụ: ở cảnh M02, người chơi cố ý ký sai HELLO hai lần; HELLO trở thành ký hiệu *yếu*. Ở lượt luyện tại Trạm trong M03, HELLO được chọn vào phần "Ôn điểm yếu" với phụ đề "AI chọn vì ôn điểm yếu · đúng 3/5". Sang ngày chơi mới, Rương Ôn ở làng khoá đúng bằng những ký hiệu đã sai.

Để phục vụ buổi trình diễn, `SignQueue` nhận một giao diện ghi đè tuỳ chọn (`ISignQueueOverride`) cho phép ép trước thứ tự ký hiệu; trò chơi thông thường không cài giao diện này.

### 3.6. Thiết kế cấu trúc mã nguồn

#### 3.6.1. Các class nhận input ký hiệu

Phần nhận input chia hai tầng: tầng `ASL.Runtime` lo kết nối với mô hình; tầng `SignQuest.UI` biến dòng dự đoán thành các *lượt ký* có kết quả và điểm số.

| Class | Tầng | Trách nhiệm |
|---|---|---|
| `AslRecognizer` | ASL.Runtime | Thành phần trung tâm: mở webcam, khởi động máy chủ, gửi khung hình, nhận kết quả, chuyển chế độ, tạm dừng/tiếp tục, phát sự kiện dự đoán và đoạn ký |
| `WebcamFeed`, `WebcamFrameTracker` | ASL.Runtime | Giữ `WebCamTexture`, nén JPEG trên CPU, đảm bảo mỗi khung camera chỉ gửi một lần |
| `IAslBackend`, `WebSocketAslBackend` | ASL.Runtime | Giao diện và cài đặt kênh truyền WebSocket |
| `AslServerLauncher` | ASL.Runtime | Khởi động máy chủ theo ba chế độ, đọc dòng trạng thái khởi động |
| `AslProtocol`, `AslHello`, `AslPrediction`, `AslWordSegment` | ASL.Runtime | Phân tích thông điệp JSON thành đối tượng C# |
| `AslFrameFlow` | ASL.Runtime | Kiểm soát số khung hình đang chờ kết quả (tối đa 2) |
| `AslWordVerifier`, `AslWordsCalibration` | ASL.Runtime | Luật xác minh từ theo mục tiêu (mục 3.3.4) |
| `SignStabilizer`, `AslWordSignFilter` | ASL.Runtime | Lọc kết quả cho chế độ nhận diện tự do (không có mục tiêu) |
| `UnityFrameRateCap` | ASL.Runtime | Giới hạn fps của Unity khi đang nhận diện để nhường CPU cho máy chủ |
| `AslSettings` | ASL.Runtime | Cấu hình (ScriptableObject): chế độ khởi động, độ phân giải, chất lượng JPEG, các ngưỡng |
| `ISignInput`, `SignInputService` | SignQuest.UI | Dịch vụ dùng chung: popup đăng ký "đang chờ ký hiệu X" (`Expect`) và trả lại (`Release`); chỉ popup đang chờ nhận được lượt ký |
| `LetterAttemptTracker` | SignQuest.UI | Biến dòng dự đoán chữ cái thành lượt ký (mục 3.3.1) |
| `WordAttemptTracker`, `SignChoiceMatcher` | SignQuest.UI | Biến các đoạn ký thành lượt ký, chọn lựa chọn khi có nhiều mục tiêu |
| `SignScorer`, `SignInputTuning` | SignQuest.UI | Tính Sign Score; tập trung mọi ngưỡng |
| `SignAttempt`, `SignLive` | SignQuest.UI | Kết quả một lượt ký; trạng thái tức thời (đang giữ tay bao lâu, đang nhận thấy gì) |
| `PopupSignLink`, `SignInputApply` | SignQuest.UI | Nối một màn hình popup với dịch vụ input: tự `Expect` khi popup lên trên cùng, `Release` khi đóng |

*Bảng 3.19. Các class nhận input ký hiệu*

```
 AslRecognizer ──OnPrediction──► SignInputService ──► LetterAttemptTracker ─┐
      │                         (Expect: owner,     ► WordAttemptTracker  ──┤
      └──OnWordSegment──────────►  kind, targets)                            │
                                                                             ▼
                                      SignAttempt {Result, Target, Seen, Score}
                                                                             │
                              chỉ gửi cho owner đang chờ (popup trên cùng)   ▼
                              EncounterFlow / DialogueFlow / LessonFlow / PracticeFlow ...
```

*Hình 3.6. Luồng dữ liệu từ dự đoán tới lượt ký*

#### 3.6.2. Các class gameplay

| Nhóm | Class | Trách nhiệm |
|---|---|---|
| Điểm vào | `Game`, `GameContext`, `GameFlows` | Tạo các dịch vụ, nạp save, nạp bản đồ và cảnh nội dung, nối HUD; ngữ cảnh dùng chung cho các flow |
| Flow (mỗi popup một flow) | `LessonFlow` | Học ký hiệu mới (ký đúng 3 lần), thưởng lần đầu, phát `learn:<glyph>` |
| | `EncounterFlow`, `EncounterRules` | Đánh quái, mở rương/cửa: chọn ký hiệu theo lượt, Sign Stance, đòn phản công, gợi ý, sát thương |
| | `DialogueFlow`, `DialogueRunner` | Chạy hội thoại, lựa chọn bằng thẻ ký hiệu |
| | `PracticeFlow` | Lượt luyện 5 lượt ở Trạm; luyện một ký hiệu từ Sổ |
| | `BookFlow` | Sổ Ký Hiệu |
| | `AcademyFlow` | Bảng bài học Học Viện (Mới / Ôn lại) |
| | `ShrineFlow` | Kích hoạt Đền và lưu tiến trình |
| | `DungeonGateFlow` | Cảnh báo cấp độ trước khi vào hầm |
| Điểm tương tác | `Interactable` (lớp cơ sở) | Tên hiển thị, bán kính, mã sự kiện, điều kiện hiện/ẩn theo nhiệm vụ hoặc cờ |
| | `NpcSpot`, `ChestSpot`, `MonsterSpot`, `DoorSpot`, `GateSpot`, `StationSpot`, `ShrineSpot`, `AcademySpot`, `DungeonGateSpot` | Mỗi loại điểm cấu hình trong Inspector và gọi flow tương ứng |
| | `InteractionController` | Tìm điểm gần nhất, hiện KeyPrompt, xử lý phím E |
| | `AreaTrigger`, `RegionTracker`, `PlayerWarp` | Vào vùng mới (banner, tên vùng trên HUD), dịch chuyển vào hầm |
| | `QuestGuide`, `CoachMarks`, `WorldLabel` | Mũi tên chỉ đường, hướng dẫn lần đầu, nhãn trên đầu đối tượng |
| Nhiệm vụ | `QuestDefinition`, `QuestLog`, `GameEvents` | Định nghĩa nhiệm vụ; theo dõi bước; kênh sự kiện dạng chuỗi |
| Vùng | `RegionDefinition`, `RegionMap`, `RegionRules` | Định nghĩa vùng, Lv đề nghị, mức cảnh báo |
| Hội thoại | `DialogueAsset`, `DialogueData` | Lời thoại, lựa chọn, sự kiện, thưởng |
| Nhân vật | `Player`, `PlayerElevation` | Di chuyển, hoạt ảnh, lên xuống tầng |

*Bảng 3.20. Các class gameplay*

Thêm một loại tình huống mới chỉ cần viết một lớp điểm tương tác mới (nếu cần hành vi mới); còn thêm một NPC, rương hay quái mới chỉ là đặt component và điền dữ liệu trong Inspector.

#### 3.6.3. Các class hệ thống học và dữ liệu

| Nhóm | Class | Trách nhiệm |
|---|---|---|
| Ký hiệu | `SignDefinition`, `SignCatalog`, `SignData` | Định nghĩa từng ký hiệu; danh mục, tra cứu, kiểm tra *dùng được* |
| | `SignHints`, `SignSequence` | Sinh gợi ý theo mức; chuỗi ký hiệu (ví dụ F rồi OPEN) |
| | `SignVideoLibrary` | Tra video mẫu theo ký hiệu |
| Tiến trình | `PlayerProgress`, `SignStats` | Cấp độ, EXP, HP, coin, cờ, nhiệm vụ hiện tại, ngày chơi; dữ liệu từng ký hiệu; phát sự kiện `Learned`, `Recorded` |
| | `Mastery` | Huy chương, nhãn cần ôn, câu giải thích lý do ôn |
| | `DayClock` | Xác định "đăng nhập mới" theo ngày thực |
| Ôn tập | `SignQueue`, `SignPick`, `ISignQueueOverride` | Bộ luật chọn ký hiệu (mục 3.5.3) |
| Lưu trữ | `SaveService`, `SaveData` | Ghi/đọc tệp `save.json` (JsonUtility) |
| | `LearningLog` | Ghi log học dạng JSON Lines, mỗi lượt ký một dòng, tách khỏi save |
| Kiểm tra nội dung | `ContentValidator`, `ContentSnapshot` | Báo ký hiệu không dùng được mà thiếu thay thế, bước nhiệm vụ không có điểm nào phát sự kiện, mã sự kiện trùng, nhiệm vụ nối vòng |
| Editor | `SignCatalogSync`, `Chapter01ContentBuilder`, `GameSceneBuilder`, các *Builder* của UI | Đồng bộ danh mục từ nhãn mô hình; sinh cảnh nội dung và cảnh trò chơi; sinh prefab giao diện |

*Bảng 3.21. Các class hệ thống học và dữ liệu*

Các mẫu thiết kế được áp dụng:

- **Hướng dữ liệu với ScriptableObject:** ký hiệu, nhiệm vụ, hội thoại, vùng đều là tài nguyên.
- **Observer qua sự kiện chuỗi:** điểm tương tác và flow phát `GameEvents.Raise(id)`; `QuestLog`, `QuestGuide` lắng nghe, các bên không phụ thuộc trực tiếp vào nhau.
- **Mediator (flow):** mỗi flow điều phối giữa popup, dịch vụ input và tiến trình.
- **Strategy:** nguồn hình camera của giao diện là một giao diện (`ICameraFeedSource`) với hai cài đặt: nguồn thật từ bộ nhận diện và nguồn giả để dựng/kiểm thử giao diện khi không có webcam.
- **Lớp thuần C#:** phần lớn logic (bộ theo dõi lượt ký, chấm điểm, `SignQueue`, `QuestLog`, save, log) không kế thừa `MonoBehaviour`, nên được kiểm thử tự động ngoài cảnh chơi.

### 3.7. Thiết kế giao diện

Bố cục 9 màn hình chính được thiết kế trước dưới dạng mockup HTML trên khung **1280×720**, sau đó dựng lại bằng UGUI theo đúng toạ độ (Canvas Scaler tham chiếu 1280×720). Mockup chỉ quyết định bố cục; hình ảnh dùng lại tài nguyên của Tiny Swords và Hero Editor 4D để đồng bộ phong cách pixel art. Các quy ước chung:

- **Ba lớp canvas:** HUD (dưới cùng), Popup, Toast (trên cùng). Popup được quản lý bằng ngăn xếp màn hình (`UIScreenStack`): Esc đóng popup trên cùng; khi có popup, điều khiển di chuyển bị khoá.
- **Camera là trung tâm:** ở mọi màn cần ký, ô camera có landmark vẽ chồng lên tay, nhãn "Nhận được: X" và thanh "Giữ tay yên 0,4 s", để người chơi luôn thấy hệ thống đang nhìn thấy gì.
- **Thời gian không phụ thuộc Sign Stance:** mọi hoạt ảnh giao diện dùng thời gian thực (unscaled time) vì trận đánh làm chậm thời gian trò chơi.
- **Màu và chữ:** bảng màu dùng chung (nền giấy da, mực nâu, xanh lam cho hành động chính, vàng cho điểm nhấn, đỏ cho HP và cảnh báo, xanh lá cho đúng); font thân văn hỗ trợ đầy đủ dấu tiếng Việt và font pixel cho tên ký hiệu (HELLO, T…).
- **Trạng thái nhận diện bằng tiếng Việt:** "Đang khởi động máy nhận diện…", "Chờ tay…", "Đang nhận diện", "Máy nhận diện không phản hồi · R để thử lại".

#### 3.7.1. Màn khám phá

HUD khám phá luôn hiện khi đi lại trong thế giới:

| Vùng | Vị trí | Nội dung |
|---|---|---|
| Thẻ nhân vật | Trái trên | Chân dung + Lv, thanh HP, thanh EXP, coin |
| Toast | Giữa trên | Thông báo ngắn ("Học xong B · +5 coin · +15 EXP") |
| Theo dõi nhiệm vụ | Phải trên | Chương, mã và tên nhiệm vụ, các bước (✓ / ○) |
| Nút menu | Trái dưới | Sổ (B), Bản đồ (M), Nhiệm vụ (J) |
| Camera nhỏ | Phải dưới | Hình camera + dải "Vừa ký HELLO · 92"; phím C ẩn/hiện |
| Nhắc tương tác | Trên đầu NPC, quái, rương | "E · Nói chuyện", "E · Đánh goblin", "E · Mở rương" |

*Bảng 3.22. Bố cục HUD khám phá*

*[Hình 3.7. Màn khám phá — chèn ảnh chụp màn hình]*

#### 3.7.2. Màn đánh quái và mở rương

Một prefab dùng cho hai biến thể (quái / rương). Khi vào trận, nền tối lại, tiêu đề "SIGN STANCE · Ký để ra đòn" (hoặc "MỞ RƯƠNG · Ký để giải khoá"); riêng biến thể quái có thanh đếm thời gian tới đòn phản công.

| Vùng | Nội dung |
|---|---|
| Cột trái | Thẻ mục tiêu (tên, Lv, HP của quái hoặc hình rương), phần thưởng, lưới 2×2 bốn mức điểm (mức hiện tại viền vàng), HP của Pim |
| Giữa | Camera lớn có landmark, "Nhận được: X", thanh giữ tay; thanh Sign Score bên dưới |
| Cột phải | Thẻ ký hiệu cần ký (kèm lý do được chọn), ô gợi ý theo mức, ô "Hay nhầm", nút "Tab · video mẫu", "Model nhận sai?" |

*Bảng 3.23. Bố cục màn đánh quái và mở rương*

*[Hình 3.8. Màn đánh quái — chèn ảnh chụp màn hình]*

#### 3.7.3. Màn học ký hiệu mới

Popup toàn màn, mở khi một tình huống cần ký hiệu chưa học. Thanh trên có nhãn "KÝ HIỆU MỚI", câu ngữ cảnh ("Goblin mang một ký hiệu bạn chưa học…") và ba chấm đánh dấu số lượt đúng. Bên trái là video mẫu và các nút điều khiển video; giữa là camera lớn, bên dưới hiện điểm và câu phản hồi của lượt vừa ký; bên phải là nghĩa, mô tả hình tay – vị trí – chuyển động, ô "Đừng nhầm với" và phần thưởng lần đầu. Ký đúng 3 lần thì ký hiệu được thêm vào Sổ và popup đóng, người chơi quay lại màn đã gọi.

*[Hình 3.9. Màn học ký hiệu mới — chèn ảnh chụp màn hình]*

#### 3.7.4. Màn Sổ Ký Hiệu

Bên trái là thanh bên với ba tab Chữ cái (ví dụ 12/26), Từ (6/100), Cần ôn (số ký hiệu), và hộp đếm huy chương Đồng/Bạc/Vàng/Kim cương. Vùng chính là lưới 6 cột các thẻ ký hiệu; thẻ cần ôn có nhãn đỏ ở góc, thẻ chưa học là ô "?" nét đứt. Danh sách dùng ScrollRect và tái sử dụng đối tượng (pool) khi đổi tab.

*[Hình 3.10. Màn Sổ Ký Hiệu — chèn ảnh chụp màn hình]*

#### 3.7.5. Màn Trạm Luyện Tập

Có hai biến thể: lượt luyện ở Trạm và luyện một ký hiệu từ Sổ. Ở biến thể Trạm, thanh tiến trình chia các phần Khởi động / Ôn điểm yếu / Kiểm tra nhanh, mỗi ô là một lượt và tô màu theo kết quả. Cột trái là thẻ ký hiệu, video mẫu (ẩn ở phần Kiểm tra nhanh) và ô gợi ý; giữa là camera lớn, thanh giữ tay, kết quả top 1/top 2; cột phải là cách ký, tiến độ tới mốc huy chương kế tiếp và 10 lượt gần nhất.

*[Hình 3.11. Màn Trạm Luyện Tập — chèn ảnh chụp màn hình]*

#### 3.7.6. Các màn khác

| Màn | Mô tả |
|---|---|
| Hội thoại NPC | Hộp thoại có chân dung và tên NPC, câu thoại, 1–3 thẻ lựa chọn bằng ký hiệu; camera vừa ở góc phải; thẻ "NHÂN VẬT MỚI" khi gặp lần đầu |
| Banner vùng mới | Tên vùng chữ lớn, phụ đề và thẻ "Ở ĐÂY CÓ" liệt kê các điểm trong vùng; không chặn điều khiển, tự ẩn sau 4 giây |
| Đền Ghi Nhớ | Kích hoạt bằng một chữ cái; bảng tóm tắt tiến trình (nhiệm vụ, Sổ, Ấn, rương, Lv, coin, số ký hiệu cần ôn); ghi rõ "không lưu vị trí"; ký YES để lưu |
| Cảnh báo hầm | Biến thể vàng/đỏ theo mức chênh Lv; Lv đề nghị, Lv hiện tại, phần thưởng, hệ quả; lựa chọn YES / NO |
| Học Viện | Bảng bài học hai mục Mới / Ôn lại; mục Ôn lại không có thưởng |
| Toast, KeyPrompt | Thông báo ngắn; nhắc phím tương tác trên đầu đối tượng |

*Bảng 3.24. Các màn hình khác*

*[Hình 3.12. Các màn hội thoại, Đền Ghi Nhớ, cảnh báo hầm — chèn ảnh chụp màn hình]*

### 3.8. Kết chương

Chương 3 đã trình bày thiết kế của SignQuest: kiến trúc tách lớp giữa máy chủ nhận diện và trò chơi; dữ liệu và bộ ký hiệu chia lớp lõi/mở rộng; hai mô hình nhận diện (CNN cho chữ cái, ensemble SignNet cho từ) cùng bộ phân đoạn, luật xác minh theo mục tiêu và công thức Sign Score; gameplay với thế giới mở dần, Sign Stance và học tại chỗ; hệ thống học gồm Sổ Ký Hiệu, gợi ý theo mức và bộ luật chọn ký hiệu ôn tập; cấu trúc mã nguồn hướng dữ liệu và giao diện lấy camera làm trung tâm. Chương 4 trình bày quá trình triển khai và kết quả thử nghiệm.

## **CHƯƠNG 4: TRIỂN KHAI VÀ THỬ NGHIỆM**

### 4.1. Triển khai mô hình AI

#### 4.1.1. Chuẩn bị dữ liệu

**Dữ liệu chữ cái.** Bộ ASL Alphabet gồm 87.000 ảnh (3.000 ảnh mỗi lớp, 29 lớp). Script `extract_alphabet_landmarks.py` chạy MediaPipe Hands trên từng ảnh (khoảng 1 giờ). MediaPipe phát hiện được tay ở **63.676 ảnh (≈ 73%)**; tỉ lệ khác nhau theo lớp, ví dụ chữ C chỉ 1.988/3.000 ảnh, chữ F 2.876/3.000. Sau khi thêm bản lật ngang, tập huấn luyện có **127.352 mẫu**, mỗi mẫu 63 số (21 × 3). Tập kiểm tra đi kèm bộ dữ liệu rất nhỏ (28 ảnh, MediaPipe chỉ thấy tay ở 14 ảnh), nên chỉ dùng để kiểm tra nhanh.

**Dữ liệu từ (v4).** Quy trình chuẩn bị gồm các bước:

1. **Tải GISLR theo phần còn thiếu:** dùng HTTP Range để đọc từng tệp trong kho nén từ xa, chỉ tải các phần chưa có, tránh tải toàn bộ (khoảng 25,5 GB nén) và tránh bị giới hạn số yêu cầu.
2. **Tải ASL Citizen theo từ cần dùng:** đọc tệp zip từ xa, chỉ lấy video của các từ thuộc bộ 100 từ và 60 ký hiệu dùng làm lớp NONE; trích landmark bằng MediaPipe Holistic 0.10.14 rồi xoá video ngay để tiết kiệm dung lượng.
3. **Lập manifest:** 100.125 clip (94.477 GISLR, 5.648 ASL Citizen). Loại 18.945 clip train/val có tay thuận xuất hiện dưới 50% số frame; lọc các biến thể ký của ASL Citizen không khớp với GISLR.
4. **Chia theo người ký:** GISLR dùng GroupKFold 5 phần theo mã người ký; phần 4 giữ riêng làm tập kiểm tra và không bao giờ được dùng khi huấn luyện. ASL Citizen dùng cách chia sẵn của bộ dữ liệu (cũng theo người ký). Kiểm tra tự động xác nhận **không người ký nào xuất hiện ở hai tập** trong cùng một nguồn.

| Nguồn | Train | Val | Test | Số người ký (train / val / test) |
|---|---|---|---|---|
| GISLR | 42.979 | 11.484 | 21.155 | 12 / 4 / 5 |
| ASL Citizen | 2.664 | 654 | 2.244 | 35 / 5 / 11 |

*Bảng 4.1. Số clip của mô hình từ theo nguồn và tập (sau lọc)*

Mỗi từ có khoảng 150–230 clip huấn luyện gộp; 9 từ có dưới 150 clip (ví dụ LION 145, CAR 139). Một số từ (ANOTHER, SHHH, ALLIGATOR…) không có video ASL Citizen nên chỉ học từ GISLR. Toàn bộ quá trình được giới hạn trong ngân sách đĩa 60 GB nhờ công cụ kiểm soát dung lượng tự viết.

#### 4.1.2. Huấn luyện mô hình chữ cái

Ba mô hình (CNN, LSTM, CNN+LSTM) được huấn luyện với cùng cấu hình:

| Tham số | Giá trị |
|---|---|
| Chia dữ liệu | 80% huấn luyện / 20% kiểm định, phân tầng theo lớp |
| Hàm mất mát, bộ tối ưu | Categorical cross-entropy, Adam |
| Số epoch, batch size | Tối đa 50, 32 |
| Callback | EarlyStopping (patience 10 theo val loss), lưu checkpoint tốt nhất theo val accuracy |
| Phần cứng | GPU GTX 1660 Ti |

*Bảng 4.2. Cấu hình huấn luyện mô hình chữ cái*

| Mô hình | Val accuracy | Macro F1 | Thời gian huấn luyện | Kích thước |
|---|---|---|---|---|
| **CNN** | **99,62%** | **0,9956** | **12 phút** | 2,24 MB |
| LSTM | 99,14% | 0,9906 | 26 phút | 0,30 MB |
| CNN+LSTM | 99,61% | 0,9955 | 34 phút | 0,44 MB |

*Bảng 4.3. Kết quả ba mô hình chữ cái*

CNN được chọn vì có độ chính xác và F1 cao nhất, thời gian huấn luyện ngắn nhất. Cần lưu ý con số trên 99% đo trên tập kiểm định tách từ cùng bộ dữ liệu (cùng điều kiện chụp, nền đồng nhất), nên lạc quan hơn so với khi dùng thật trên webcam. Khi chơi thử, nhóm ghi nhận mô hình nhận ổn các chữ có hình tay khác biệt (B, L, Y, F, W…) và còn nhầm trong nhóm nắm tay (A/S/T/E). Đây là lý do trò chơi yêu cầu giữ tay 0,4 giây với độ tin cậy ≥ 0,8 và thiết kế riêng phòng luyện cặp A/T.

*[Hình 4.1. Ma trận nhầm lẫn của mô hình chữ cái (results/alphabet/cm_cnn.png)]*

*[Hình 4.2. Learning curve của mô hình chữ cái (results/alphabet/history_cnn.png)]*

#### 4.1.3. Huấn luyện mô hình từ

**Các phiên bản trước.** Mô hình từ đã qua ba phiên bản. Phiên bản v2/v3 dùng 120 từ, mỗi frame 225 đặc trưng (33 điểm tư thế + 2 × 21 điểm tay), chuẩn hoá về 30 frame, so sánh ba kiến trúc:

| Mô hình (v3) | Val accuracy (chia ngẫu nhiên) | Macro F1 | Thời gian huấn luyện |
|---|---|---|---|
| CNN | 79,68% | 0,7964 | 3,76 giờ |
| LSTM (BiLSTM + Multi-head attention) | 75,85% | 0,7568 | 2,96 giờ |
| CNN+LSTM | 79,63% | 0,7964 | 4,52 giờ |

*Bảng 4.4. Kết quả mô hình từ phiên bản v3*

Khi đánh giá lại CNN v3 trên video webcam của **người ký mới** (ASL Citizen), độ chính xác chỉ còn **40,96%** (581 clip, 40 từ trùng) và **35,98%** trên 17 từ cốt truyện trùng. Nguyên nhân là tập kiểm định v3 chia ngẫu nhiên nên cùng người ký với tập huấn luyện, che giấu hiện tượng quá khớp theo người ký. Phát hiện này dẫn tới việc thiết kế lại toàn bộ ở phiên bản v4: dữ liệu mới (thêm ASL Citizen), chia theo người ký, 104 điểm và 808 đặc trưng, kiến trúc SignNet, lớp NONE và xác minh theo mục tiêu.

**Huấn luyện hai giai đoạn (v4).**

| | Stage A – huấn luyện trước | Stage B – tinh chỉnh |
|---|---|---|
| Dữ liệu | GISLR, 250 lớp | GISLR + ASL Citizen, 101 lớp (100 từ + NONE) |
| Khởi tạo | Ngẫu nhiên | Trọng số Stage A, thay lớp đầu ra 250 → 101 |
| Bộ tối ưu | AdamW, lr đỉnh 1e-3, OneCycle, weight decay 0,05 | 5 epoch đầu đóng băng backbone (lr đầu ra 1e-3); sau đó lr backbone 1e-4, lr đầu ra 1e-3, cosine decay |
| Số epoch | 150 | Tối đa 80, early stopping patience 12 |
| Khác | Batch 128, label smoothing 0,1, AMP fp16, gradient clip 1,0 | Lấy mẫu cân bằng lớp; trọng số ASL Citizen ×3 (đúng miền webcam); lớp NONE ≈ 8% mỗi epoch |
| Chọn checkpoint | Val top-1 | Macro F1 trên phần ASL Citizen của tập kiểm định |

*Bảng 4.5. Cấu hình huấn luyện hai giai đoạn của SignNet*

Stage A chỉ đạt 63,37% top-1 trên người ký giữ lại (mục tiêu ban đầu 75%), do chỉ có 12 người ký huấn luyện nên mô hình quá khớp theo người ký (train 97% so với val 60% ở lần chạy đầu). Nhóm đã kiểm tra lại các bước lật tay, chuẩn hoá, mặt nạ và tỉ lệ khung hình để loại trừ lỗi code, tăng dropout (0,2/0,5) và bỏ các clip quá ngắn. Vì Stage A chỉ là bước khởi tạo, nhóm bù bằng một lần chạy Stage A thứ hai trên 16 người ký để có **hai bộ khởi tạo** khác nhau cho ensemble.

| Mô hình Stage B | Khởi tạo | ASL Citizen test top-1 | Macro F1 | Top-1 (31 từ cốt truyện + NONE) | Thời gian |
|---|---|---|---|---|---|
| seed 0 | A (12 người ký) | 90,69% | 0,9104 | 96,05% | 2,26 giờ |
| seed 1 | A | 89,75% | 0,9085 | 95,78% | 1,43 giờ |
| seed 2 | A | 88,86% | 0,8996 | 94,29% | 1,45 giờ |
| seed 0 | B (16 người ký) | 92,52% | 0,9268 | 95,78% | 0,94 giờ |
| seed 1 | B | 89,33% | 0,9137 | 93,15% | 1,00 giờ |
| seed 2 | B | 92,34% | 0,9287 | 95,52% | 1,53 giờ |
| **Ensemble 6 mô hình** | | **93,94%** | **0,9439** | **96,75%** | — |

*Bảng 4.6. Kết quả từng mô hình SignNet và ensemble trên ASL Citizen test*

**Hiệu chỉnh.** Nhiệt độ T được tối ưu trên tập kiểm định theo negative log-likelihood (T = 0,755). Ngưỡng mỗi từ được chọn trên tập kiểm định để tỉ lệ chấp nhận sai không quá 2%; danh sách từ hay nhầm lấy từ ma trận nhầm lẫn. Ba thông tin này được lưu trong `calibration.json`.

**Ablation.** Để đo đóng góp của từng cải tiến, nhóm huấn luyện các cấu hình tăng dần và đánh giá trên cùng tập ASL Citizen test:

| # | Cấu hình | Top-1 (101 lớp) | Top-3 | Macro F1 |
|---|---|---|---|---|
| 1 | SignNet từ đầu, tiền xử lý v3 (theo cổ tay, 30 frame) | 82,46% | 95,72% | 0,8283 |
| 2 | + tiền xử lý v4 (theo thân, 808 đặc trưng) | 88,29% | 97,37% | 0,8919 |
| 3 | + tăng cường dữ liệu | 92,20% | 98,26% | 0,9241 |
| 4 | + huấn luyện trước trên GISLR (1 seed) | 90,69% | 97,37% | 0,9104 |
| 5 | + ensemble 3 seed + temperature scaling | 90,69% | 97,37% | 0,9146 |
| 6 | + ensemble 6 mô hình (2 khởi tạo) — **mô hình cuối** | **93,94%** | **98,78%** | **0,9439** |

*Bảng 4.7. Kết quả ablation của mô hình từ*

Đóng góp lớn nhất đến từ tiền xử lý v4 (+5,8 điểm), tăng cường dữ liệu (+3,9 điểm) và ensemble hai khởi tạo (+3,2 điểm). Huấn luyện trước không cho lợi ích rõ ràng khi so một seed, vì độ dao động giữa các seed (88,9–92,5%) lớn hơn khác biệt.

*[Hình 4.3. Learning curve của Stage A và Stage B (results/words_v4/pretrain, finetune)]*

#### 4.1.4. Đóng gói và suy luận

**Xuất ONNX.** Mô hình chữ cái được xuất từ Keras sang `alphabet_cnn.onnx` (758 KB; đầu vào [batch, 21, 3], đầu ra softmax 29 lớp). Mỗi SignNet được xuất thành một tệp ONNX với đầu vào `x (1, T, 808)` và `mask (1, T)`, trục T động, opset 17. Tính đúng đắn được kiểm tra bằng kiểm thử tự động:

- Chữ cái: so Keras với ONNX trên 300 bộ landmark ngẫu nhiên và trên ảnh mẫu; sai lệch tối đa 8·10⁻¹⁷, nhãn dự đoán trùng 100%.
- Từ: so PyTorch với ONNX Runtime trên 100 mẫu test, sai lệch tuyệt đối tối đa < 10⁻⁴; mã tiền xử lý trong máy chủ được so với kết quả "chuẩn" (golden) sinh từ mã gốc của kho huấn luyện.
- Một kiểm thử riêng chạy máy chủ khi chặn import Keras, PyTorch, h5py, đảm bảo máy chủ không còn phụ thuộc các thư viện này.

**Cấu trúc máy chủ.** Thư mục `ASLServer~/` (dấu `~` để Unity không nhập thư mục này như tài nguyên) gồm:

| Module | Vai trò |
|---|---|
| `server.py` | Máy chủ WebSocket, in dòng trạng thái khởi động, watchdog tiến trình cha, nâng ưu tiên tiến trình |
| `engine.py` | `AslSession` (một phiên nhận diện), `Detectors` (MediaPipe Hands và Holistic, tạo một lần, dùng chung) |
| `models.py` | Nạp hai mô hình ONNX và nhãn |
| `segmenting.py` | `GameSegmenter`, đo fps luồng khung hình |
| `protocol.py` | Tạo và phân tích thông điệp (giao thức v2) |
| `words_v4/` | Landmark, đặc trưng, bộ phân đoạn gốc (chép nguyên từ kho huấn luyện) và ensemble ONNX |
| `tests/` | Kiểm thử pytest |

*Bảng 4.8. Các module của máy chủ nhận diện*

**Đóng gói.** Script `build.ps1` chạy PyInstaller ở chế độ onedir, tạo `dist/asl_server/asl_server.exe` cùng thư viện, khoảng **397 MB**. Khi build trò chơi, một hook của Unity tự chép thư mục này vào `StreamingAssets/ASLServer` của bản build; nếu thiếu `dist/`, quá trình build dừng sớm và báo lỗi rõ ràng. Nhờ vậy người chơi chỉ cần chạy tệp `.exe` của trò chơi, không cần cài Python.

**Tối ưu thời gian khởi động.** Lần đầu tích hợp, máy chủ mất tới 43 giây mới sẵn sàng khi Unity khởi động nó, trong khi nạp mô hình chỉ mất 0,7 giây. Phân tích bằng `python -X importtime` cho thấy MediaPipe tự import TensorFlow nếu máy có cài, kéo theo nhiều thư viện nặng. Nhóm xử lý bằng ba bước: chặn import TensorFlow trong máy chủ; chuyển mô hình chữ cái sang ONNX để bỏ Keras/PyTorch; làm nóng (warm-up) bộ dò MediaPipe bằng một ảnh đen trước khi báo sẵn sàng (0,3 giây), để lần chuyển chế độ đầu tiên không bị khựng. Unity chờ dòng `ASL_SERVER_READY` (tối đa 180 giây) rồi mới kết nối, và hiển thị giai đoạn khởi động cho người chơi.

### 4.2. Triển khai trò chơi

#### 4.2.1. Thế giới và màn chơi

Bản đồ được dựng bằng Tilemap từ bộ Tiny Swords theo cấu trúc lớp ở mục 2.2.2. Công cụ Editor của nhóm sinh địa hình và rải công trình (1 lâu đài, 1 tháp, khoảng 8 nhà, 3 trại lính, 4 tu viện, 11 khu vực quái), sau đó chỉnh tay. Mỗi tầng địa hình có collider riêng; cầu thang dùng trigger để chuyển tầng. Camera Cinemachine bám theo Pim.

Nội dung Chương 0–1 nằm trong cảnh `Chapter01_Content.unity`, được công cụ `Chapter01ContentBuilder` sinh lần đầu, bám theo các công trình có sẵn (lâu đài là Lâu Đài Bình Minh, một tu viện là Học Viện, trại lính là Trạm Luyện Tập, các khu vực quái là chỗ đặt goblin). Người làm bản đồ có thể mở cùng lúc `Map.unity` và cảnh nội dung (chỉnh sửa nhiều cảnh) để kéo lại vị trí mà không đụng vào tệp bản đồ. Vì bản đồ hiện chưa có hầm thật, Hầm D1 là một vùng tách biệt của bản đồ, cửa hầm dịch chuyển Pim tới đó.

Nội dung gồm 8 tài nguyên nhiệm vụ (M01–M08), 8 tài nguyên hội thoại (Bà Vú, hai dân làng, Lễ Chọn Kế Vị, Pháp sư Lam, phòng cặp A/T…), 5 tài nguyên vùng và danh mục ký hiệu 126 mục. Công cụ `Tools/SignQuest/Validate Content` kiểm tra toàn bộ nội dung; kiểm tra này cũng chạy trong bộ kiểm thử tự động.

*[Hình 4.4. Toàn cảnh bản đồ Chương 0–1 (Docs/MapPreview.png)]*

#### 4.2.2. Kết nối mô hình với trò chơi

Toàn bộ phần nhận diện được đóng gói trong prefab `SignInput`, đặt một lần trong cảnh `Game.unity`. Luồng hoạt động:

1. Khi trò chơi khởi động, `AslRecognizer` khởi động máy chủ ở trạng thái tạm dừng (webcam tắt) để không chiếm CPU khi người chơi chỉ đi lại.
2. Khi một popup cần ký, `PopupSignLink` gọi `SignInputService.Expect(owner, kind, targets)`. Dịch vụ bật webcam, gửi `set_mode` cho máy chủ theo loại ký hiệu (chữ/từ) và đặt mục tiêu cho bộ theo dõi tương ứng.
3. Mỗi kết quả của máy chủ đi qua bộ theo dõi lượt ký. Khi có một lượt hoàn chỉnh, `SignAttempt` chỉ được gửi tới popup đang chờ (owner); nếu trong lúc đó một popup khác đã chiếm quyền, lượt ký không bị giao nhầm.
4. Khi popup đóng, `Release` trả lại quyền; nếu không còn ai chờ, webcam được tắt.

Các cơ chế xử lý sự cố:

- **Lỗi camera** (không mở được hoặc ngừng giao khung) không làm sập máy chủ; lần bật tiếp theo sẽ thử mở lại webcam.
- **Máy chủ mất kết nối:** tự thử khởi động lại một lần; nếu vẫn lỗi, hiện "Máy nhận diện không phản hồi · R để thử lại".
- **Phím dự phòng F5/F6** tạo lượt ký đúng/sai giả cho popup đang chờ, đi qua đúng các hàm xử lý như lượt ký thật, nên toàn bộ luồng trò chơi vẫn chạy khi camera hỏng.
- **Giới hạn fps của Unity** (mặc định 60) khi đang nhận diện, để nhường CPU cho máy chủ.

#### 4.2.3. Đánh quái và mở rương

`EncounterFlow` hiện thực luồng ở Hình 3.5:

- `Run(request)` lấy ký hiệu đầu tiên từ `request.NextSign(0)`. Nếu ký hiệu chưa có trong Sổ, `LessonFlow.Require` mở màn học trước, học xong mới mở trận.
- Khi vào trận với quái, `Time.timeScale` được đặt 0,25 (Sign Stance) và luôn được khôi phục khi popup đóng, kể cả khi người chơi thoát giữa chừng.
- `Tick` chạy mỗi frame với thời gian thực để đếm tới đòn phản công của quái, chỉ khi popup đang ở trên cùng.
- Mỗi `SignAttempt` được ghi vào tiến trình (`PlayerProgress.Record`), sau đó `EncounterRules` quyết định trúng hay trượt, sát thương theo mức điểm và mức gợi ý kế tiếp.
- Khi thắng hoặc mở xong, flow cộng thưởng, ghi cờ (`goblin-1:defeated`, `chest:…:opened`), phát sự kiện cho nhiệm vụ và đóng popup sau 1,2 giây để người chơi kịp thấy kết quả.

Mọi luật đánh quái nằm trong lớp thuần `EncounterRules` (trúng khi lượt đúng và điểm ≥ 60; sát thương 7/10/14; gợi ý tăng khi sai, tối đa 3), có kiểm thử tự động.

#### 4.2.4. Hệ thống học và thu thập dữ liệu

**Ghi nhận lượt ký.** `PlayerProgress.Record(glyph, attempt)` cập nhật `SignStats` của ký hiệu (số lần thử, số lần đúng, 10 lượt gần nhất, ký hiệu bị nhầm thành, ngày chơi) rồi phát sự kiện `Recorded`. `LearningLog` lắng nghe sự kiện này và ghi thêm một dòng JSON vào tệp `learning_log.jsonl`. Ví dụ một dòng (minh hoạ):

```json
{"time":"2026-11-15T10:21:33.512","type":"attempt","place":"bia-lang","quest":"M07","source":"monster",
 "target":"O","kind":"letter","result":"wrong","seen":"C","score":0,"confidence":0.42,"stability":0.81,"speed":0.67}
```

Có ba loại dòng: `learned` (học xong ký hiệu), `attempt` (một lượt ký) và `report` (người chơi bấm "Model nhận sai?"). Log được ghi liên tục vào một tệp duy nhất cho mỗi người chơi qua nhiều lần chơi, tách khỏi tệp save. Từ log có thể dựng lại: tiến độ học của từng người, số lượt ký theo nơi (NPC, quái, rương, Trạm), và **ma trận nhầm lẫn thực tế** giữa ký hiệu mục tiêu và ký hiệu mô hình nhìn thấy.

**Lưu tiến trình.** `SaveService` ghi `PlayerProgress` thành `save.json` trong thư mục dữ liệu của người dùng (`persistentDataPath/SignQuest/`). Theo thiết kế, tiến trình chỉ được lưu khi người chơi ký YES ở Đền Ghi Nhớ, và chỉ lưu tiến trình chứ không lưu vị trí: khi vào lại, Pim xuất hiện ở Đền đã lưu gần nhất (hoặc nhà Bà Vú). Dữ liệu được chuyển sang các kiểu phẳng để tuần tự hoá bằng `JsonUtility`.

**Ngày chơi.** `DayClock` so ngày hiện tại với ngày đăng nhập gần nhất; nếu sang ngày mới thì tăng ngày chơi, làm Rương Ôn hồi lại và các ký hiệu chưa luyện từ hôm trước trở thành *đến hạn*.

**Đồng bộ danh mục.** Mỗi khi mô hình được huấn luyện lại, chạy `Sync Sign Catalog` để cập nhật danh mục theo nhãn mới và liệt kê ký hiệu còn thiếu video, mô tả hoặc nghĩa tiếng Việt.

### 4.3. Kết quả thử nghiệm

#### 4.3.1. Môi trường thử nghiệm

| Hạng mục | Cấu hình |
|---|---|
| Máy huấn luyện | GPU NVIDIA GeForce GTX 1660 Ti 6 GB, Windows 10 Pro, Python 3.12, CUDA 12.4 |
| Máy chạy trò chơi | Laptop CPU Intel Core i5-13500H, Windows 11, RAM [cần bổ sung] |
| Webcam | [Tên webcam — cần bổ sung]; yêu cầu 640×480 @ 30 fps, thực tế giao 15 khung/giây trong điều kiện ánh sáng phòng |
| Phần mềm | Unity 6000.3.7f1; Python 3.11; MediaPipe 0.10.14; ONNX Runtime 1.30.0 |
| Kiểm thử tự động | pytest cho máy chủ (78/78 đạt, lần chạy ngày 03/11/2026); Unity EditMode cho mã C# (276/276 đạt trong Test Runner, ngày 28/10/2026) [cập nhật số liệu lần chạy cuối] |

*Bảng 4.9. Môi trường thử nghiệm*

#### 4.3.2. Kết quả mô hình AI

**Mô hình chữ cái:** độ chính xác kiểm định 99,62%, macro F1 0,9956 (Bảng 4.3). Mô hình chạy trên mỗi khung hình với thời gian không đáng kể so với MediaPipe.

**Mô hình từ** (ensemble 6 SignNet, ASL Citizen test: 2.127 clip webcam của người ký chưa từng thấy):

| Chỉ số | Kết quả | Mục tiêu đặt ra | Đạt |
|---|---|---|---|
| Top-1, 101 lớp | 93,94% | ≥ 85% | ✓ |
| Top-3, 101 lớp | 98,78% | — | |
| Macro F1 | 0,9439 | — | |
| Top-1, 31 từ cốt truyện + NONE | 96,75% | ≥ 90% | ✓ |
| Recall thấp nhất trong từ cốt truyện | 84,6% (GO, WAIT) | ≥ 80% | ✓ |
| Số từ mở rộng có recall < 60% | 0 | ≤ 10 | ✓ |
| TAR khi FAR ≤ 2% (xác minh kiểu trò chơi) | 98,30% tại FAR 1,13% | ≥ 97% | ✓ |
| ECE (trước → sau hiệu chỉnh) | 0,0718 → 0,0210 | giảm | ✓ |
| Top-1 trên GISLR test (miền điện thoại, tham khảo) | 82,98% | — | |

*Bảng 4.10. Kết quả mô hình từ trên tập người ký mới*

So sánh công bằng nhất với phiên bản cũ là trên cùng 239 clip của 17 từ cốt truyện có trong cả hai phiên bản: v3 đạt 35,98%, v4 đạt **95,82%**.

Các cặp nhầm nhiều nhất chủ yếu liên quan tới lớp NONE (ký hiệu ngoài từ vựng bị nhận thành STAY, HELICOPTER, EMPTY…; hoặc JUMP, HIDE, WAIT bị từ chối thành NONE). Theo hướng thiết kế của trò chơi, nhầm *sang* NONE là lỗi an toàn: người chơi bị yêu cầu ký lại chứ không bị phạt.

*[Hình 4.5. Ma trận nhầm lẫn của ensemble trên 31 từ cốt truyện (results/words_v4/eval/cm_test_asl_citizen_gdd.png)]*

*[Hình 4.6. Đường cong TAR theo FAR (results/words_v4/eval/tar_far_test_asl_citizen.png)]*

**Thử trực tiếp trước webcam.** Vì chưa có nhãn đúng cho từng đoạn ký trực tiếp, nhóm đo tỉ lệ đoạn bị từ chối (ra NONE):

| Cách ký | Số đoạn | Bị từ chối | Bị từ chối ở đoạn ngắn |
|---|---|---|---|
| Ký liên tục, thường giữ tay trên cao | 126 | 56% | 39% |
| **Ký từng từ rồi hạ tay** | 36 | **25%** | **8%** |

*Bảng 4.11. Tỉ lệ từ chối khi thử trực tiếp*

Kết quả cho thấy khi người chơi **ký một từ rồi hạ tay**, đoạn được cắt gọn và gần như luôn ra một từ; giữ tay quá 3 giây làm đoạn chạm trần 64 frame, lẫn động tác thừa và hay bị từ chối. Đây là cơ sở cho luật kết thúc đoạn khi hạ tay (mục 3.3.3) và câu hướng dẫn "ký xong thì hạ tay" trong trò chơi. Các từ được nhận ổn định khi thử gồm HELLO, GOODBYE, HAT, NO, OPEN, YES, STUCK, PLEASE, ANOTHER, THANK-YOU (THANK-YOU chỉ nhận khi ký đúng dạng trong dữ liệu: tay chạm cằm rồi đưa ra trước, xuống). Trong trò chơi, ký HELLO ở màn luyện tập đạt 98 điểm (c 0,96; s 0,93; v 1,00).

[Bổ sung: bảng tỉ lệ đúng của 18 ký hiệu lõi khi ký 10 lần mỗi ký hiệu trên máy và phòng trình diễn.]

#### 4.3.3. Hiệu năng hệ thống

| Chỉ số | Kết quả đo | Ghi chú |
|---|---|---|
| MediaPipe Holistic, ngoài Unity | ~55 ms/khung | Máy huấn luyện: 47 ms |
| MediaPipe Holistic khi Unity đang chạy (Editor) | ~130 ms → ~85 ms | Sau khi tắt power throttling và nâng ưu tiên tiến trình máy chủ |
| MediaPipe Holistic trong bản build | ~57–65 ms | Chế độ từ |
| Ensemble 6 ONNX trên CPU (T = 64) | p50 22,6 ms, p95 26,6 ms | Chỉ chạy khi kết thúc đoạn hoặc khi chấm sớm |
| Nén JPEG trong Unity | ~7,2 ms/khung | Nén trực tiếp trên mảng điểm ảnh, không qua GPU |
| Thời gian chờ giữa hai khung ở máy chủ | 15–19 ms → ~3 ms | Nhờ gửi tối đa 2 khung song song |
| Tốc độ nhận diện trong Editor | ~12,7 fps | Webcam chỉ giao 15 khung/giây |
| Tốc độ nhận diện trong bản build | [cần đo] | Ước tính 14–15 fps; mục tiêu ≥ 20 fps |
| Khởi động máy chủ (bản exe) | Nạp thư viện ~6 s, làm nóng bộ dò 0,3 s | Lần chạy đầu có thể chậm hơn do phần mềm diệt virus quét |
| Dung lượng máy chủ đóng gói | 397 MB | Trước tối ưu: 941 MB |

*Bảng 4.12. Kết quả đo hiệu năng*

Nút thắt của hệ thống là MediaPipe Holistic chạy trên CPU, không phải mô hình ONNX. Các tối ưu đã thực hiện gồm: chặn import thư viện thừa, chuyển sang ONNX Runtime, làm nóng bộ dò, gửi song song tối đa 2 khung, nén JPEG trên CPU, chỉ gửi mỗi khung camera một lần, nâng ưu tiên tiến trình máy chủ, giới hạn fps của Unity khi nhận diện, và co giãn ngưỡng của bộ phân đoạn theo fps thực tế. Ngoài ra, webcam chỉ giao 15 khung/giây (thường do thiếu sáng khiến thời gian phơi sáng dài), nên tăng ánh sáng phòng cũng là một cách tăng fps thực tế.

[Bổ sung: fps và độ trễ từ lúc hạ tay tới khi có kết quả, đo trên bản build ở máy trình diễn.]

#### 4.3.4. Thử nghiệm với người học

[Phần này cần bổ sung số liệu sau buổi thử nghiệm. Dưới đây là thiết kế thử nghiệm đề xuất.]

**Mục tiêu:** đánh giá người chơi có học và nhớ được ký hiệu sau khi chơi SignQuest hay không.

**Đối tượng:** [N] người chưa biết ASL, [độ tuổi, nghề nghiệp].

**Quy trình:**

1. *Kiểm tra trước (pre-test):* người tham gia xem nghĩa tiếng Việt của 18 ký hiệu lõi và thử ký; ghi số ký hiệu ký đúng.
2. *Chơi:* chơi Chương 0–1 trong khoảng [20–30] phút.
3. *Kiểm tra ngay sau (post-test):* ký lại 18 ký hiệu, không có video và gợi ý.
4. *Kiểm tra trễ (delayed test):* sau [3–7] ngày, ký lại 18 ký hiệu.

Kết quả đúng/sai được chấm bởi [người chấm / mô hình / cả hai]; dữ liệu trong `learning_log.jsonl` được dùng để phân tích số lượt luyện và độ chính xác theo từng ký hiệu.

| Người tham gia | Pre-test (/18) | Post-test (/18) | Delayed test (/18) | Số lượt ký trong game | Độ chính xác trong game |
|---|---|---|---|---|---|
| P1 | | | | | |
| P2 | | | | | |
| … | | | | | |
| **Trung bình** | | | | | |

*Bảng 4.13. Kết quả thử nghiệm với người học (mẫu)*

#### 4.3.5. Đánh giá trải nghiệm người dùng

[Phần này cần bổ sung số liệu sau buổi thử nghiệm.]

Sau buổi chơi, người tham gia trả lời bảng hỏi gồm hai phần:

- **Thang SUS** (System Usability Scale) [28]: 10 câu, thang Likert 5 mức, cho điểm khả năng sử dụng từ 0 đến 100.
- **Câu hỏi riêng về trò chơi** (Likert 5 mức): mức độ hứng thú; cảm nhận về độ chính xác nhận diện; mức hữu ích của video mẫu và gợi ý; mức công bằng của Sign Score; mong muốn tiếp tục chơi.

| Tiêu chí | Điểm trung bình | Ghi chú |
|---|---|---|
| Điểm SUS (0–100) | | |
| Hứng thú khi chơi | | |
| Nhận diện chính xác | | |
| Video mẫu và gợi ý hữu ích | | |
| Sign Score phản ánh đúng chất lượng ký | | |
| Muốn tiếp tục chơi | | |

*Bảng 4.14. Kết quả khảo sát trải nghiệm (mẫu)*

[Bổ sung: các nhận xét định tính quan sát được khi người chơi chơi thử, ví dụ chỗ người chơi lúng túng, ký hiệu hay bị từ chối.]

### 4.4. Kết chương

Chương 4 đã trình bày quá trình chuẩn bị dữ liệu, huấn luyện và đóng gói hai mô hình, cùng việc triển khai trò chơi và kết nối với mô hình. Mô hình chữ cái đạt 99,62% trên tập kiểm định; mô hình từ đạt 93,94% top-1 trên 101 lớp và 98,30% TAR tại FAR 1,13% trên webcam của người ký mới, tăng mạnh so với phiên bản trước (khoảng 36–41%). Hệ thống chạy hoàn toàn cục bộ, bản đóng gói máy chủ 397 MB; nút thắt hiệu năng là MediaPipe Holistic trên CPU, tốc độ nhận diện hiện khoảng 12–15 fps. Kết quả thử nghiệm với người học sẽ được bổ sung sau buổi thử nghiệm.

## **KẾT LUẬN**

**1. Kết quả đạt được**

- Xây dựng được hai mô hình nhận diện ASL chạy thời gian thực trên webcam thông thường: mô hình chữ cái (CNN, 99,62% trên tập kiểm định) và mô hình từ (ensemble 6 SignNet, 93,94% trên 101 lớp với người ký chưa từng thấy, 98,30% TAR tại FAR 1,13% khi xác minh theo mục tiêu).
- Xây dựng máy chủ nhận diện cục bộ dùng ONNX Runtime, đóng gói kèm trò chơi, khởi động và tắt tự động, có cơ chế phục hồi khi lỗi.
- Đề xuất và hiện thực cơ chế biến dự đoán của mô hình thành lượt ký có kết quả (đúng / sai / không chắc), luật xác minh theo mục tiêu và công thức Sign Score.
- Xây dựng trò chơi SignQuest với Chương 0–1 (5 vùng, 8 nhiệm vụ chính), trong đó mọi tương tác chính thực hiện bằng ký hiệu; hệ thống học gồm Sổ Ký Hiệu, gợi ý theo mức, huy chương thông thạo và bộ luật chọn ký hiệu ôn tập xác định, minh bạch.
- Kiến trúc hướng dữ liệu: thêm ký hiệu, nhiệm vụ, hội thoại không cần sửa lõi trò chơi; có công cụ đồng bộ và kiểm tra nội dung, kèm bộ kiểm thử tự động cho cả máy chủ và trò chơi.
- Log học ghi mỗi lượt ký, vừa phục vụ người học vừa là dữ liệu thực tế để cải thiện mô hình.

**2. Các hạn chế**

- **Độ chính xác khi dùng thật thấp hơn trên tập kiểm tra.** Mô hình từ nhận tốt khi người chơi ký đúng dạng trong dữ liệu và hạ tay sau khi ký; ký theo biến thể khác hoặc giữ tay lâu thì hay bị từ chối. Mô hình chữ cái huấn luyện trên một bộ dữ liệu chụp trong điều kiện đồng nhất, còn nhầm trong nhóm nắm tay (A/S/T/E).
- **Ngưỡng xác minh của nhiều từ thấp** (khoảng 70/100 từ có ngưỡng 0, chỉ cần lọt top 3), nên với từ mục tiêu khó, hệ thống có thể chấp nhận dễ hơn mong muốn; cần thêm điều kiện chặn khi NONE đứng đầu.
- **Chữ J và Z** là ký hiệu có chuyển động nhưng mô hình chữ cái chỉ nhìn từng khung hình.
- **Hiệu năng phụ thuộc CPU:** MediaPipe Holistic trên Windows chỉ chạy CPU; tốc độ hiện khoảng 12–15 fps, chưa đạt mục tiêu 20 fps; máy chủ đóng gói còn nặng (397 MB).
- **Ngôn ngữ:** đồ án dùng ASL, chưa hỗ trợ Ngôn ngữ ký hiệu Việt Nam. Giấy phép ASL Citizen chỉ cho phép sử dụng phi thương mại.
- **Nội dung và đánh giá:** mới có Chương 0–1; thử nghiệm với người học quy mô nhỏ, chưa đủ để kết luận về hiệu quả ghi nhớ dài hạn.
- Chỉ chạy trên Windows có webcam.

**3. Định hướng phát triển**

- **Mở rộng sang VSL:** thu thập dữ liệu VSL (có thể bắt đầu từ chính log và mẫu "Model nhận sai" trong trò chơi), huấn luyện lại; kiến trúc trò chơi đã tách khỏi bộ ký hiệu cụ thể.
- **Cải thiện mô hình:** dùng dữ liệu thực tế từ log để tinh chỉnh; mô hình chữ cái theo chuỗi để nhận J, Z; bổ sung dữ liệu "động tác không phải ký hiệu" cho lớp NONE.
- **Tăng hiệu năng:** chạy suy luận trên GPU hoặc trực tiếp trong Unity; thử các mô hình landmark nhẹ hơn; đưa việc nén ảnh ra luồng phụ.
- **Thuật toán ôn tập thích ứng:** thay luật đến hạn theo ngày bằng lịch giãn cách dạng SM-2 dựa trên Sign Score.
- **Nhận diện câu ngắn:** chuỗi nhiều từ liên tiếp cho các thử thách nâng cao.
- **Mở rộng nội dung và nền tảng:** thêm chương, boss, chế độ nhiều người chơi; phiên bản điện thoại; bảng theo dõi tiến độ cho giáo viên.

## **TÀI LIỆU THAM KHẢO**

[1] World Health Organization, *World Report on Hearing*, Geneva: WHO, 2021.

[2] W. C. Stokoe, "Sign Language Structure: An Outline of the Visual Communication Systems of the American Deaf," *Studies in Linguistics: Occasional Papers*, no. 8, 1960.

[3] S. Deterding, D. Dixon, R. Khaled, L. Nacke, "From game design elements to gamefulness: defining 'gamification'," in *Proc. 15th International Academic MindTrek Conference*, 2011, pp. 9–15.

[4] R. M. Ryan, E. L. Deci, "Self-determination theory and the facilitation of intrinsic motivation, social development, and well-being," *American Psychologist*, vol. 55, no. 1, pp. 68–78, 2000.

[5] M. Sailer, L. Homner, "The gamification of learning: A meta-analysis," *Educational Psychology Review*, vol. 32, pp. 77–112, 2020.

[6] M. P. J. Habgood, S. E. Ainsworth, "Motivating children to learn effectively: Exploring the value of intrinsic integration in educational games," *Journal of the Learning Sciences*, vol. 20, no. 2, pp. 169–206, 2011.

[7] J. Hattie, H. Timperley, "The power of feedback," *Review of Educational Research*, vol. 77, no. 1, pp. 81–112, 2007.

[8] D. Wood, J. S. Bruner, G. Ross, "The role of tutoring in problem solving," *Journal of Child Psychology and Psychiatry*, vol. 17, no. 2, pp. 89–100, 1976.

[9] A. Collins, J. S. Brown, S. E. Newman, "Cognitive apprenticeship: Teaching the crafts of reading, writing, and mathematics," in L. B. Resnick (Ed.), *Knowing, Learning, and Instruction*, Hillsdale, NJ: Erlbaum, 1989, pp. 453–494.

[10] H. L. Roediger, J. D. Karpicke, "Test-enhanced learning: Taking memory tests improves long-term retention," *Psychological Science*, vol. 17, no. 3, pp. 249–255, 2006.

[11] H. Ebbinghaus, *Über das Gedächtnis*, Leipzig: Duncker & Humblot, 1885.

[12] N. J. Cepeda, H. Pashler, E. Vul, J. T. Wixted, D. Rohrer, "Distributed practice in verbal recall tasks: A review and quantitative synthesis," *Psychological Bulletin*, vol. 132, no. 3, pp. 354–380, 2006.

[13] S. Leitner, *So lernt man lernen*, Freiburg: Herder, 1972.

[14] N. Kornell, R. A. Bjork, "Learning concepts and categories: Is spacing the 'enemy of induction'?," *Psychological Science*, vol. 19, no. 6, pp. 585–592, 2008.

[15] C. Lugaresi et al., "MediaPipe: A Framework for Building Perception Pipelines," arXiv:1906.08172, 2019.

[16] F. Zhang et al., "MediaPipe Hands: On-device Real-time Hand Tracking," arXiv:2006.10214, 2020.

[17] D. Li, C. Rodriguez, X. Yu, H. Li, "Word-level Deep Sign Language Recognition from Video: A New Large-scale Dataset and Methods Comparison," in *Proc. IEEE Winter Conference on Applications of Computer Vision (WACV)*, 2020.

[18] A. Desai et al., "ASL Citizen: A Community-Sourced Dataset for Advancing Isolated Sign Language Recognition," in *Advances in Neural Information Processing Systems (NeurIPS) Datasets and Benchmarks Track*, 2023.

[19] Google, "Google – Isolated Sign Language Recognition," Kaggle Competition, 2023. [Online]. Available: https://www.kaggle.com/competitions/asl-signs

[20] A. Nagaraj, "ASL Alphabet," Kaggle Dataset, 2018. [Online]. Available: https://www.kaggle.com/datasets/grassknoted/asl-alphabet

[21] A. Vaswani et al., "Attention Is All You Need," in *Advances in Neural Information Processing Systems (NeurIPS)*, 2017.

[22] Q. Wang et al., "ECA-Net: Efficient Channel Attention for Deep Convolutional Neural Networks," in *Proc. IEEE/CVF Conference on Computer Vision and Pattern Recognition (CVPR)*, 2020.

[23] C. Guo, G. Pleiss, Y. Sun, K. Q. Weinberger, "On Calibration of Modern Neural Networks," in *Proc. International Conference on Machine Learning (ICML)*, 2017.

[24] S. Hochreiter, J. Schmidhuber, "Long Short-Term Memory," *Neural Computation*, vol. 9, no. 8, pp. 1735–1780, 1997.

[25] ONNX, "Open Neural Network Exchange." [Online]. Available: https://onnx.ai ; ONNX Runtime: https://onnxruntime.ai

[26] Unity Technologies, *Unity 6 Manual*. [Online]. Available: https://docs.unity3d.com

[27] Pixel Frog, "Tiny Swords," itch.io. [Online]. Available: https://pixelfrog-assets.itch.io/tiny-swords

[28] J. Brooke, "SUS: A 'quick and dirty' usability scale," in P. W. Jordan et al. (Eds.), *Usability Evaluation in Industry*, London: Taylor & Francis, 1996, pp. 189–194.

[29] PopSign AI, Georgia Institute of Technology và Google. [Online]. Available: https://www.popsign.org

[30] Google, "SignTown," 2021. [Online]. Available: https://sign.town

[31] Google, "MediaPipe Holistic," MediaPipe Solutions documentation. [Online]. Available: https://github.com/google-ai-edge/mediapipe

[32] O. Koller, "Quantitative Survey of the State of the Art in Sign Language Recognition," arXiv:2008.09918, 2020.

[33] Z. Cao, G. Hidalgo, T. Simon, S.-E. Wei, Y. Sheikh, "OpenPose: Realtime Multi-Person 2D Pose Estimation using Part Affinity Fields," *IEEE Transactions on Pattern Analysis and Machine Intelligence*, vol. 43, no. 1, pp. 172–186, 2021.


[34] I. Loshchilov, F. Hutter, "Decoupled Weight Decay Regularization," in *Proc. International Conference on Learning Representations (ICLR)*, 2019.
