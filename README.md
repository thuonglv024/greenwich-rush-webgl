# Greenwich Rush

[**Chơi trên trình duyệt**](https://thuonglv024.github.io/greenwich-rush-webgl/) · [Cách chơi](#cách-chơi) · [Hoạt ảnh](#hoạt-ảnh) · [Mở dự án](#mở-dự-án)

Sư tử bị thầy giáo đuổi qua sân trường. Sau năm giây, cậu tăng tốc và bỏ thầy lại phía sau. Đường chạy cứ nhanh dần. Liệu cậu có vượt qua được những chồng bài tập và deadline phía trước?

![Thầy giáo ôm sách đuổi theo sư tử](readme/chase.gif)

## Cách chơi

Nhấn **Space** hoặc **nhấp chuột trái** để đóng hướng dẫn. Nhấn lần nữa để bắt đầu. Sư tử tự chạy, bạn chỉ cần chọn lúc nhảy. Hãy nhảy qua vật cản dưới đất và chạy bên dưới những vật cản trên cao.

| Vật phẩm | Tác dụng |
| --- | --- |
| Trái tim | Hồi một tim, tối đa ba tim. |
| Khiên | Sư tử mặc giáp và được bảo vệ khỏi một lần va chạm. |
| Energy | Sư tử lái máy bay, tăng tốc và vượt qua vật cản. |
| Stress | Tốc độ chạy tăng dần. Sư tử nhảy thấp hơn, lên chậm hơn và rơi nhanh hơn. |

Điểm tăng theo quãng đường. Khi hết tim, hãy chờ hết hoạt cảnh để quay lại màn hình hướng dẫn và thử phá kỷ lục.

## Hoạt ảnh

| Đứng chờ | Chạy | Nhảy | Lái máy bay | Thầy giáo |
| :---: | :---: | :---: | :---: | :---: |
| ![Sư tử đứng chờ](readme/idle.gif) | ![Sư tử chạy](readme/run.gif) | ![Sư tử nhảy](readme/lion-jump-full.gif) | ![Sư tử lái máy bay](readme/energyrun.gif) | ![Thầy giáo chạy](readme/teacher.gif) |

<details>
<summary><strong>Xem Knight Lion mặc giáp, nhảy và tháo giáp</strong></summary>

Khi nhặt khiên, sư tử chuyển sang bộ giáp hiệp sĩ. Giáp tự tháo khi khiên hết thời gian hoặc vỡ do va chạm. Đường chạy tạm thời không có vật cản trong lúc mặc và tháo giáp.

![Knight Lion mặc giáp, nhảy và trở lại trang phục thường](readme/knight-lion.gif)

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
