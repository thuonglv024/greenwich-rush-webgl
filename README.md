# Greenwich Rush

[**Chơi trên trình duyệt**](https://thuonglv024.github.io/greenwich-rush-webgl/) · [Cập nhật mới](#cập-nhật-mới) · [Cách chơi](#cách-chơi) · [Vật phẩm](#vật-phẩm) · [Vật cản](#hoạt-ảnh-vật-cản-theo-tốc-độ) · [Hoạt ảnh](#hoạt-ảnh) · [Mở dự án](#mở-dự-án)

Sư tử bị thầy giáo đuổi qua sân trường. Sau năm giây, cậu tăng tốc và bỏ thầy lại phía sau. Đường chạy cứ nhanh dần. Liệu cậu có vượt qua được những chồng bài tập và deadline phía trước?

![Thầy giáo ôm sách đuổi theo sư tử](readme/chase.gif)

## Phòng chơi trực tuyến

[Chơi ngay](https://thuonglv024.github.io/greenwich-rush-webgl/) · [Top 5 trực tiếp cho màn hình lớn](https://thuonglv024.github.io/greenwich-rush-webgl/top5.html)

Nhập biệt danh công khai và chọn **Vào chơi**. Mỗi người chạy một lượt riêng. Phòng có 20 suất. Khi phòng đầy, người vào trước được ưu tiên. Bắt đầu trong 45 giây khi đến lượt. Hết tim hoặc rời phòng sẽ trả suất cho người kế tiếp. Chơi lại sẽ xếp hàng từ đầu.

Top 5 giữ điểm cao nhất theo mã trình duyệt. Khi bằng điểm, ai đạt trước xếp trên. Đổi máy hoặc xóa dữ liệu trang sẽ tạo mã mới. Màn hình trực tiếp tự cập nhật sau mỗi lượt và không chiếm suất chơi.

Máy chủ dùng Cloudflare Workers và SQLite Durable Objects. Cấu hình trong [online](online/). Để thử cục bộ, chạy `npx wrangler dev --local --port 8796` trong thư mục này với dữ liệu trống, rồi phục vụ thư mục `docs` ở `http://127.0.0.1:8096`. Kiểm thử bằng `node test.cjs` với thư viện `ws`. Khi đổi máy chủ, cập nhật địa chỉ WebSocket trong room.js và top5.html cùng nguồn cho phép trong worker.mjs.

## Cập nhật mới

**Đường chạy ven sông** đi từ sân gạch Greenwich sang đường nhựa rồi trở lại sân trường. Các lớp thành phố, cầu, mái vòm và bờ sông cuộn với tốc độ khác nhau. Khi tốc độ tăng, cảnh xa cuộn chậm lại so với mặt đường và gợn nước dịu đi.

| Sân trường | Ven sông ban đêm |
| --- | --- |
| ![Đường gạch trong Play Mode](readme/riverside-day.png) | ![Đường nhựa trong Play Mode](readme/riverside-night.png) |

- **Nhịp chướng ngại vật đa dạng hơn.** Hai vật cản dưới đất có thể xuất hiện liên tiếp. Giữa hai lần nhảy, số lượng và vị trí vật cản trên cao cũng thay đổi. Vật cản chỉ bắt đầu xuất hiện khi giáo viên đã ra khỏi màn hình. Vật cản dưới đất tránh vùng nối đường gạch và đường nhựa. Khi nhận hoặc hết hiệu ứng Giáp, Stress hay Energy, các vật cản hiện có sẽ biến mất.
- **Vật phẩm xuất hiện ở cả hai độ cao.** Có món nằm trên đường đáp xuống, có món lơ lửng trên quỹ đạo nhảy. Vật phẩm xuất hiện tối đa hai lần liên tiếp trong cùng một vùng cao hoặc thấp.
- **Nhảy liên tiếp dễ hơn.** Game ghi nhớ lệnh nhảy trong 0,16 giây. Bạn có thể nhấn ngay trước khi chạm đất để sư tử bật lên khi tiếp đất.
- **Giáp và máy bay có phản hồi va chạm.** Màn hình rung nhẹ và phát tiếng va chạm ngay cả khi sư tử không mất tim. Hình sư tử mặc giáp khi nhảy cũng được phóng lớn để cân đối với dáng chạy.
- **Stress thay đổi theo tốc độ.** Vùng sáng tròn bám theo sư tử khi nhảy. Càng chạy nhanh, vùng sáng càng rộng và cú nhảy càng bớt nặng. Tim, điểm và biểu tượng vật phẩm vẫn sáng rõ.

## Cách chơi

Nhấn **Space** hoặc **nhấp chuột trái** để đóng hướng dẫn. Nhấn lần nữa để bắt đầu. Sư tử tự chạy, bạn dùng cùng phím hoặc nút chuột để nhảy qua vật cản dưới đất. Khi gặp vật cản trên cao, hãy chạy bên dưới.

Điểm tăng theo quãng đường. Khi hết tim, bạn có thể chờ hết hoạt cảnh hoặc **nhấp đúp 3 lần liên tiếp** (6 lần nhấp hoặc chạm) để quay lại màn hình hướng dẫn.

## Vật phẩm

| Hoạt ảnh | Vật phẩm | Tác dụng |
| :---: | --- | --- |
| ![Trái tim đập và tỏa những tim nhỏ](readme/heart.gif) | **Trái tim** | Hồi một tim, tối đa ba tim. |
| ![Khiên phát sáng màu xanh](readme/shield.gif) | **Khiên** | Mặc giáp hiệp sĩ và đỡ **một lần va chạm**. Giáp tự tháo khi hết thời gian. |
| ![Lon Energy lấp lánh ánh vàng](readme/energy.gif) | **Energy** | Lái máy bay, tăng tốc và vượt qua vật cản. Các vệt sáng chạy ngang màn hình khi bay. |
| ![Đám mây Stress với những tia sét](readme/stress.gif) | **Stress** | Tốc độ tăng dần, tầm nhìn thu hẹp. Sư tử nhảy thấp hơn, lên chậm hơn và rơi nhanh hơn. |

## Hoạt ảnh vật cản theo tốc độ

Cả 10 prefab từ Rock 001 đến Rock 010 đều có hoạt ảnh pixel art. Khi tốc độ thực tế đạt 15 đơn vị/giây, vật cản đang xuất hiện và vật cản mới chuyển sang **Basic**. Khi tốc độ giảm xuống dưới 13, vật cản trở lại **Normal**. Khoảng đệm này giúp hình ảnh ổn định khi tốc độ dao động.

Ở chế độ Basic, máy ảnh không bật flash, đèn bàn đứng yên và biểu đồ được giản lược. Tờ đề thi dùng một khung hình tĩnh. Sinh viên mỹ thuật giữ nguyên hoạt ảnh vẽ tranh ở cả hai chế độ.

Để chỉnh ngưỡng, xem `EnterBasic` và `ExitBasic` trong [ObstacleAnimation.cs](Assets/Scripts/ObstacleAnimation.cs). Mỗi prefab lưu các sprite và thời lượng từng khung hình theo giây. Khi tái sử dụng vật cản, hoạt ảnh bắt đầu lại theo tốc độ hiện tại. Việc đổi sprite giữ nguyên vùng va chạm.

| Vật cản | Normal | Basic |
| --- | :---: | :---: |
| 001 · **Deadline** | <img src="readme/obstacles/001-normal.gif" width="144" alt="Deadline Normal"> | <img src="readme/obstacles/001-basic.gif" width="144" alt="Deadline Basic"> |
| 002 · **Đề thi** | <img src="readme/obstacles/002-normal.gif" width="144" alt="Đề thi Normal"> | <img src="readme/obstacles/002-basic.gif" width="144" alt="Đề thi Basic"> |
| 003 · **Bạn cùng lớp** | <img src="readme/obstacles/003-normal.gif" width="144" alt="Bạn cùng lớp Normal"> | <img src="readme/obstacles/003-basic.gif" width="144" alt="Bạn cùng lớp Basic"> |
| 004 · **Tượng mèo suy tư** | <img src="readme/obstacles/004-normal.gif" width="144" alt="Tượng mèo suy tư Normal"> | <img src="readme/obstacles/004-basic.gif" width="144" alt="Tượng mèo suy tư Basic"> |
| 005 · **Vovinam** | <img src="readme/obstacles/005-normal.gif" width="144" alt="Vovinam Normal"> | <img src="readme/obstacles/005-basic.gif" width="144" alt="Vovinam Basic"> |
| 006 · **Vovinam đối kháng** | <img src="readme/obstacles/006-normal.gif" width="144" alt="Vovinam đối kháng Normal"> | <img src="readme/obstacles/006-basic.gif" width="144" alt="Vovinam đối kháng Basic"> |
| 007 · **Sinh viên IT** | <img src="readme/obstacles/007-normal.gif" width="144" alt="Sinh viên IT Normal"> | <img src="readme/obstacles/007-basic.gif" width="144" alt="Sinh viên IT Basic"> |
| 008 · **Thuyết trình** | <img src="readme/obstacles/008-normal.gif" width="144" alt="Thuyết trình Normal"> | <img src="readme/obstacles/008-basic.gif" width="144" alt="Thuyết trình Basic"> |
| 009 · **Sinh viên mỹ thuật** | <img src="readme/obstacles/009-normal.gif" width="144" alt="Sinh viên mỹ thuật Normal"> | <img src="readme/obstacles/009-normal.gif" width="144" alt="Sinh viên mỹ thuật Basic"> |
| 010 · **Nhiếp ảnh** | <img src="readme/obstacles/010-normal.gif" width="144" alt="Nhiếp ảnh Normal"> | <img src="readme/obstacles/010-basic.gif" width="144" alt="Nhiếp ảnh Basic"> |

## Hoạt ảnh

### Sư tử và thầy giáo

| Đứng chờ | Chạy | Nhảy | Lái máy bay | Thầy giáo |
| :---: | :---: | :---: | :---: | :---: |
| ![Sư tử đứng chờ](readme/idle.gif) | ![Sư tử chạy](readme/run.gif) | ![Sư tử nhảy](readme/lion-jump-full.gif) | ![Sư tử lái máy bay](readme/energyrun.gif) | ![Thầy giáo chạy](readme/teacher.gif) |

### Knight Lion

| Mặc giáp | Chạy | Nhảy | Tháo giáp |
| :---: | :---: | :---: | :---: |
| ![Sư tử mặc giáp khi nhặt khiên](readme/knight-equip.gif) | ![Sư tử chạy trong bộ giáp](readme/knight-run.gif) | <img src="readme/knight-jump-large.gif" width="208" alt="Sư tử mặc giáp nhảy và tiếp đất"> | ![Sư tử tháo giáp và tiếp tục chạy](readme/knight-remove.gif) |

<details>
<summary><strong>Xem hiệu ứng khi nhận Stress</strong></summary>

Khi sư tử chạm vào đám mây Stress, màn hình tối dần từ phía xa. Vùng sáng tròn đi theo sư tử khi nhảy và mở rộng khi tốc độ tăng. Bạn vẫn nhìn rõ số tim, điểm và biểu tượng vật phẩm.

![Sư tử nhặt Stress rồi nhảy qua vật cản trong vùng sáng tròn](readme/stress-effect.gif)

</details>

<details>
<summary><strong>Xem cảnh kết thúc</strong></summary>

Khi sư tử ngủ gục, thầy chạy trở lại, nhẹ nhàng đắp chăn cho cậu rồi mỉm cười.

![Thầy đắp chăn cho sư tử](readme/goodnight.gif)

</details>

## Mở dự án

1. Mở thư mục gốc bằng Unity Hub với **Unity 2022.3.16f1**.
2. Mở [Main Scene](Assets/Scenes/Main%20Scene.unity) và nhấn **Play**.
3. Để xuất bản web, cài **WebGL Build Support**, chọn **File → Build Settings → WebGL** và nhấn **Switch Platform**. Đặt **Compression Format** thành **Disabled** rồi build vào thư mục `docs`.

| Thư mục | Nội dung |
| --- | --- |
| [Assets/Scripts](Assets/Scripts) | Điều khiển nhân vật, vật cản, vật phẩm và chuyển cảnh |
| [Assets/Animations](Assets/Animations) | Animator và các clip chuyển động |
| [Assets/Sprites](Assets/Sprites) | Pixel art của nhân vật, vật phẩm và bối cảnh |
| [docs](docs) | Bản WebGL cho GitHub Pages |

**Tác giả** · thuonglv
