# Bàn giao map Crimson Tide

## Mở bản hoàn thiện

1. Giải nén `D:/Download/Crimson_Tide_Map_Final.zip`. Thư mục `Crimson_Tide_Map_Final` bên trong chứa `Assets`, `Packages` và `ProjectSettings`.
2. Dùng Unity Hub thêm thư mục đó và mở bằng **Unity 6000.6.3f1** (revision `45d8eee7de74`). Project dùng URP 2D. Chờ Unity hoàn tất resolve package và import.
3. Mở **`Assets/Scenes/Map_Development.unity`**, GUID `8a422249d657c9e41a236f0643471489`. Build Settings đang giữ scene gốc `Map.unity`. Mở scene phát triển trực tiếp để xem hoặc tích hợp map.

`Packages/manifest.json` và `packages-lock.json` đi kèm project. Không có package trỏ tới đường dẫn cục bộ hoặc package nhúng. Package Git `com.coplaydev.unity-mcp` dùng repository `https://github.com/CoplayDev/unity-mcp.git`, thư mục `/MCPForUnity`, nhánh `main`. Lockfile ghi hash `81542a7e86292b5c4c21b1782c5af23b567f45ce`. Máy mới cần Git khả dụng trên PATH và khả năng tải package từ GitHub và Unity Package Registry nếu chưa có cache. Chưa chạy import lại từ ZIP.

## Các nhóm chính trong Hierarchy

| Nhóm | Nội dung |
| --- | --- |
| `Ground_Grid`, `Water_Grid`, `Landscape \| Wetlands and Coast` | Tilemap địa hình, nước, nền rừng, đường mòn và bãi cát |
| `Canopy Fade` | 693 tán rừng và đầm lầy, 17 mặt nạ |
| `Building_Roofs`, `House 01…06 … Interior` | Roof Fade cho 6 nhà, 76 sprite nội thất, 42 collider đồ đạc |
| `Map_Colliders` | 444 collider cây rừng, 88 collider cây đầm lầy, composite tường và biên biển 332 đỉnh |
| `Woodland Pond` | Hồ giữa rừng và collider khép kín 45 đỉnh |
| `Swamp Water Gameplay` | Phân vùng nông/sâu khoảng 62/38, 14 biên nước sâu, giới hạn mép đầm và gợn chân dùng pool |
| `Sea Shore Swash` | Nước tràn bờ, nước rút, bọt và cát ẩm. `TM_Sae` giữ 22.744 ô biển và texture độ sâu đã duyệt |
| `Environmental Dressing` | 156 chi tiết trang trí trong 5 nhóm |
| `Global Light 2D`, `Environment Atmosphere` | Ánh sáng ban ngày âm u, sương cục bộ và bóng nền dùng một renderer |

## Tích hợp nhân vật

Dùng chung một Transform tại **điểm chân**. Với nhân vật có sẵn, gán Transform vào trường **Target** trên `Canopy Fade`, `Building_Roofs` và `Swamp Water Gameplay → Shallow Water Footsteps`. Với nhân vật spawn lúc chạy, gọi `SetTarget(playerFeet)` trên cả ba controller sau spawn và `ClearTarget(playerFeet)` khi despawn. Giữ tham chiếu đúng nhân vật cũ khi respawn để tránh xóa target mới.

Xem [Canopy Fade](CANOPY_FADE_HANDOFF.md), [Roof Fade](ROOF_FADE_HANDOFF.md) và [hiệu ứng lội nước](SHALLOW_WATER_HANDOFF.md). Các controller chỉ đọc Transform. Với nhân vật điều khiển bằng vật lý, dùng Collider2D và Rigidbody2D theo hệ thống di chuyển của nhóm. Kiểm tra layer nhân vật va chạm với **Map** và **Water**, đồng thời đặt Sorting Order nhân vật cao hơn gợn nước.

## Tinh chỉnh hình ảnh

- **Ánh sáng** — chỉnh Color và Intensity trên `Global Light 2D`. Bản duyệt dùng RGBA (0,89; 0,94; 1; 1), Intensity 0,88.
- **Sương** — bật tắt `Environment Atmosphere`. Material `Assets/MapDevelopmentLandscape/Atmosphere/OvercastAtmosphere.mat` có màu sương, mật độ từng vùng, cường độ bóng nền và tốc độ trôi.
- **Sóng biển** — chỉnh `Landward travel`, `Wave period`, `Part of cycle spent advancing` và các màu bọt/cát ẩm trên `Assets/Sprites/Water/ShoreSwash/ShoreWave.mat`. Bản duyệt dùng **1,35 đơn vị**, **3,6 giây**, pha tiến 0,36 chu kỳ. Đây là hiệu ứng hiển thị. Dữ liệu độ sâu chính thức nằm tại `Assets/Sprites/Water/SeaDepthCoastline/SeaHeightMap.png`.

## Kiểm thử và lưu ý

- Kiểm tra cuối trên scene đã lưu ghi nhận 0 Missing Script, 0 tham chiếu thiết yếu bị thiếu và 0 lỗi Console trong Play Mode lẫn sau khi trở về Edit Mode. Đã kiểm tra nhanh tán cây, mái Kho phía Nam và gợn nước nông bằng Transform chân tạm. Các đối tượng kiểm thử đã được dọn.
- Tận dụng kết quả trước cho 6 cửa, tuyến rừng lên đầm lầy, tương tác Rigidbody2D bán kính 0,22 với hồ, nước sâu, collider môi trường và chu kỳ nước tràn bờ. Scene hoàn thiện giữ các dữ liệu này.
- Chỉ số tham khảo trong Unity Editor, 60 frame trên RTX 3050 Laptop ở 2560 × 1440, trung vị 9,21 ms/frame, khoảng 108,6 FPS. Đây là phép đo ngắn với camera hiện có và Transform thử. Chưa tích hợp hoặc kiểm thử nhân vật chính thức.
- ZIP giữ scene `Map_Preview` vì tiện ích Editor bake biển cũ tham chiếu trực tiếp. Bản Recovery và scene review Canopy Fade độc lập được để ngoài ZIP. Các file nguồn trong workspace được giữ nguyên.

## Mốc Git và bản sao lưu

| Commit | Nội dung |
| --- | --- |
| `9deaa69e965ad9bd0591ecb9b6b46eb7dabda5c9` | Nền map, collider môi trường và Canopy Fade ban đầu |
| `7ca9015edb9d09a95e698ecf5cbcec571cecd40b` | Nội thất, collider đồ đạc và mái |
| `575293cc5723f9a6360936832efedd39d7f25e78` | Roof Fade |
| `e8dfe692472e08fb6054a560cb9f423821940fa4` | Canopy Fade cây nhỏ, hồ và gameplay đầm lầy |
| `2075959fc38fbdc4b56a7fb9bfd961ec53f11713` | Độ sâu biển theo bờ mới |
| `2fdf7462b3a92efc9385bd5b048b095fa156517d` | Nước tràn bờ và cát ẩm |
| `c1251233ba933135b5ee61882d7fddea913daf8e` | Trang trí môi trường |
| `5bf35c29ea184c4b3e4e8d2f3770cecde6f2df9f` | Ánh sáng và sương đã duyệt |

Bản sao lưu cuối nằm tại `D:/Download/crimson-tide/UserSettings/MapBackups/map-final-20261216T212904`. Thư mục này lưu ZIP khôi phục, mã SHA-256, danh sách dependency và kết quả kiểm thử. Bản nộp chính thức nằm tại `D:/Download/Crimson_Tide_Map_Final.zip`. Các commit ở trên nằm trên nhánh local `main`.
