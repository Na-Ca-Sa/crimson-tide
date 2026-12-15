# Bàn giao nước biển tạm thời

`Map_Preview` đang mở và có thay đổi chưa lưu. Ba asset dưới đây đã tồn tại riêng trên đĩa. Material đã lưu đúng các giá trị tinh chỉnh thủ công trong Unity. File Scene trên đĩa vẫn là bản chưa lưu các tham chiếu Stage One, nên khi mở lại cần gán chúng theo hướng dẫn.

| Asset | Đường dẫn project |
|---|---|
| Shader Graph | `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaDepthPreview.shadergraph` |
| Material | `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaWaterMaterial.mat` |
| Depth Texture | `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaHeightMap.png` |
| Scene xem thử | `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/Map_Preview.unity` |

## Thiết lập đang dùng

| Điều khiển | Giá trị |
|---|---|
| Shallow Water Color | RGB (0.2862745, 0.7882353, 0.737255), Alpha 1 |
| Deep Water Color | RGB (0.157, 0.40, 0.53), Alpha 1 |
| Shallow Opacity | 0.35 |
| Deep Opacity | 1.00 |
| Depth Fade | 1.00 |
| CurrentWorldTexturePos | (9, -131, 0, 0) |
| CurrentWorldTextureScale | 1/146 |
| Height Map | SeaHeightMap.png, 146 × 146, kênh R tuyến tính, 0 nông và 1 sâu |

Toàn bộ thuộc tính shader đang có, tham chiếu texture, scale/offset và thiết lập render nằm trong `unity-preview-state.json`. Bản `SeaWaterMaterial.mat.saved` giữ nguyên YAML Material thực tế, kể cả các giá trị serialized và GUID. Tham chiếu texture hiệu ứng dùng các asset hiện có của project.

## Áp dụng lại trên một bản thử

1. Mở hoặc tạo bản Scene thử riêng. Trên `Water_Grid/TM_Sae`, gán `SeaWaterMaterial` vào **Tilemap Renderer → Material**. Scene hiện tại dùng Sorting Layer `Default`, Order `2`. Gán đúng Material của biển để tránh thay đổi hồ hoặc `TM_Sae (1)`.
2. Kiểm tra Material dùng `Shader Graphs/SeaDepthPreview` và trường `HeightMap` trỏ đến `SeaHeightMap.png`. Dùng gốc và tỷ lệ ở trên nếu hình dạng biển và hệ tọa độ giữ nguyên.
3. Cấu hình Component `WaterHeightmapGenerator` trên `Water_Grid/WaterManager` với `waterTilemap = TM_Sae`, `waterMaterial = SeaWaterMaterial`, `useSeaCoast = true`, `maxShoreDistance = 6`, `seaCoastCorner = (87, -89)`, `saveFolderPath = Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6` và `fileName = SeaHeightMap.png`. Chỉ cần cấu hình bước này khi muốn bake lại.

## Bake lại khi mở rộng biển hoặc sửa đường bờ

1. Thử trên Scene riêng. Tạo bản sao của Material biển trong một thư mục bake mới và chọn một đường dẫn PNG chưa tồn tại. Giữ Shader Graph và các thông số màu đã duyệt trên bản Material mới.
2. Trên bản Material mới, xóa tham chiếu `_HeightMap` cũ và đặt `WaterManager` ghi vào thư mục/tên PNG mới. Generator kiểm tra quyền sở hữu đầu ra, nên Material vẫn trỏ đến PNG cũ sẽ làm lệnh dừng khi ghi sang đường dẫn mới.
3. Chọn `TM_Sae`, bật `useSeaCoast`, lấy `maxShoreDistance = 6` làm điểm bắt đầu và xác minh lại `seaCoastCorner` theo bờ mới. Nhánh biển hiện lấy mép hướng vào đất liền của hai đoạn bờ. Nếu bờ đổi hướng hoặc đổi dạng đáng kể, kiểm tra lại đoạn bờ mà điểm gấp khúc mô tả trước khi bake.
4. Trên menu ngữ cảnh của Component, chạy **Tạo và Lưu Ảnh Nông Sâu**. Dùng lệnh của Component với cấu hình mới. Lệnh Editor thử cũ được gắn với Scene và SHA-256 của lượt Preview trước.
5. Kiểm tra PNG mới có vùng nông và sâu, import Linear, Bilinear, Clamp và không nén. Generator cập nhật `_HeightMap`, gốc và tỷ lệ của Material mới. Sau khi bản đồ thay đổi, dùng gốc và tỷ lệ mới do Generator ghi. Gán Material mới cho `TM_Sae` trong bản thử và kiểm tra bờ, mép ngoài khơi, sóng và bọt trong Unity.

## Xác minh

Material đã được lưu bằng thao tác lưu riêng asset. Scene vẫn mở với thay đổi chưa lưu. SHA-256 của 21 file được bảo vệ, byte Scene Preview trên đĩa, Shader Graph và Depth Texture khớp trước/sau. Nhật ký kiểm thử YAML không được chạy lại.
