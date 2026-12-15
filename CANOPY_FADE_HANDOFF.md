# Tích hợp Canopy Fade trong Crimson Tide

Canopy Fade làm mờ từng tán che vị trí chân nhân vật và phục hồi màu, alpha ban đầu khi nhân vật đi ra. Hệ thống áp dụng cho SpriteRenderer tán rừng, tán đầm lầy và từng ô tán đủ lớn trong TM_Decoration. Collider thân cây hoạt động độc lập với tán.

## Thiết lập nhân vật

1. Tìm GameObject **Canopy Fade** trong Map_Development. Component trên đó là **CrimsonTide.CanopyFadeController**.
2. Nếu nhân vật có sẵn trong scene, gán Transform ở **chân nhân vật** vào trường **Target**. Có thể dùng một đối tượng con ở chân nếu pivot chính nằm cao hơn.
3. Nếu nhân vật được spawn lúc chạy, gán tham chiếu controller cho hệ thống spawn, rồi gọi từ mã C#:

        using CrimsonTide;

        // Khi spawn hoặc respawn
        canopyFade.SetTarget(playerFeet);

        // Khi nhân vật cụ thể này rời scene
        canopyFade.ClearTarget(playerFeet);

SetTarget thay thế target hiện tại. ClearTarget chỉ xóa đúng Transform đã giao, nên một lần despawn muộn của nhân vật cũ sẽ không xóa tham chiếu nhân vật mới. Nếu target bị hủy, tán tự phục hồi. Có thể để trống Target ở scene bàn giao. Nhân vật không cần thêm component, tag, Rigidbody2D hay Collider2D để kích hoạt fade. Rigidbody2D và Collider2D trên nhân vật chỉ phục vụ di chuyển và va chạm theo cấu hình của nhóm.

## Tinh chỉnh và thêm cây

| Inspector | Mặc định | Ý nghĩa |
|---|---:|---|
| Faded Alpha | 0,20 | Hệ số nhân trên alpha ban đầu |
| Fade In Duration | 0,25 giây | Thời gian làm mờ |
| Fade Out Duration | 0,40 giây | Thời gian phục hồi |
| Entry Padding | 0,08 đơn vị | Vùng đệm khi bước vào |
| Exit Padding | 0,32 đơn vị | Giữ trạng thái khi đi sát mép |
| Overlap Opacity Limit | 0,30 | Giới hạn độ che tổng hợp khi nhiều tán chồng nhau |

- Giữ tán trên Sorting Layer và Order phù hợp để tán có thể che nhân vật trước khi fade. Ở map hiện tại, tán dùng Sorting Layer **Default**, với Order phổ biến từ 7 đến 12. Kiểm tra thứ tự cùng renderer của nhân vật thật.
- Khi thêm cây tĩnh, giữ renderer tán riêng. Dùng nhóm **Forest and Swamp Canopy**, hoặc child **Canopy_Renderer** dưới cây thuộc **Forest_Canopy**. Khi vẽ bằng Tilemap, mỗi ô trong **TM_Decoration** tương ứng một tán. Các sprite đầm lầy được nhận theo danh sách tán lá đã duyệt.
- Chạy **Tools → Crimson Tide → Configure Canopy Fade** ở Edit Mode sau khi thêm cây hoặc chỉnh transform. Công cụ cập nhật controller hiện có và tạo mặt nạ alpha 24 × 24 theo sprite nguồn.
- Chỉ mục không gian được tạo lúc controller bật, dựa trên vị trí tán tĩnh. Nếu gameplay sinh cây hoặc dời cây trong lúc chạy, cần mở rộng đăng ký và cập nhật chỉ mục cho cây động.

## Bàn giao GitHub sau khi duyệt scene

- Assets/Scripts/CanopyFadeController.cs và CanopyFadeController.cs.meta
- Assets/Editor/CanopyFadeAuthoring.cs và CanopyFadeAuthoring.cs.meta
- Assets/Scenes/Map_Development.unity sau khi duyệt và lưu, cùng Map_Development.unity.meta hiện có nếu chưa có trên branch
- CANOPY_FADE_HANDOFF.md

Scene tiếp tục tham chiếu các asset map đã có từ các lượt trước. Nếu branch tích hợp chưa có chúng, đưa chúng lên cùng bản map đã duyệt. Khi ghép nhân vật thật, kiểm tra lại pivot chân, thứ tự render, kích thước collider, tốc độ di chuyển và luồng spawn/respawn.

## Kiểm thử trong Unity

Đã chạy Play Mode trên bản sao của scene, với một nhân vật thử dùng Rigidbody2D Dynamic và CircleCollider2D bán kính 0,22. Nhân vật và bản scene thử đã được dọn khỏi project. Kết quả 20/20 kiểm tra đạt:

- Tán giữ nguyên màu khi không có target hoặc khi target ở ngoài, có alpha trung gian khi mờ và khi hồi, rồi khôi phục đúng màu gốc.
- Mép tán giữ trạng thái khi nhân vật qua lại vùng đệm. Di chuyển nhanh qua nhiều vùng không để lại tán mờ.
- Ba tán chồng nhau cùng mờ, với độ che tổng hợp khoảng 0,30. Tán ở xa tiếp tục hiển thị bình thường.
- Tán rừng lớn, tán đầm lầy và ô tán riêng trong TM_Decoration đều phản ứng. Ô Tilemap khôi phục cả cờ màu sau hiệu ứng.
- Nhân vật thử đi dưới tán và qua điểm trên đường mòn; thân cây vẫn chặn Rigidbody2D. Tường và mép biển vẫn chặn phép quét Physics2D.
- Hủy target, đăng ký target mới và tắt controller đều cho kết quả phục hồi đúng.

Bản scene đang mở gồm 353 SpriteRenderer tán rừng, 95 SpriteRenderer tán đầm lầy và 115 tán Tilemap, tổng cộng 563 tán.

## Bản scene chính đã duyệt

- Dùng **Assets/Scenes/Map_Development.unity**. GUID của scene chính được giữ nguyên. Target để trống để nhóm gán Transform ở chân nhân vật trong Inspector hoặc gọi SetTarget từ hệ thống spawn. Khi respawn, đăng ký Transform mới; khi despawn, ClearTarget chỉ xóa target khớp.
- Với nhân vật top-down điều khiển bằng vật lý, cấu hình Rigidbody2D **Dynamic**, Gravity Scale **0** và giữ cố định xoay Z nếu bộ điều khiển cần. Dùng Collider2D **Is Trigger tắt** cho phần va chạm chính của nhân vật. Các thiết lập này phục vụ di chuyển và va chạm, còn Canopy Fade chỉ đọc Transform.
- Thân cây và tường dùng layer vật lý **Map**; biên biển dùng **Water**. Layer **Default** hiện va chạm với cả hai. Nếu dùng layer nhân vật riêng, kiểm tra hai cặp va chạm này được bật trong **Physics 2D Layer Collision Matrix**. Kiểm tra Sorting Layer và Order của nhân vật riêng với layer vật lý.
- Scene ứng viên khôi phục đã qua 8 kiểm tra nhanh trong Play Mode, với 0 lỗi runtime. Nhân vật thử chỉ tồn tại trong Play Mode. Bản đã kiểm thử được chuyển nguyên nội dung sang scene chính, giữ GUID và không chạy bake nước.
- Dùng **CANOPY_FADE_GITHUB_FILES.md** để chọn đúng các asset và file .meta khi đưa map sang GitHub. Bỏ qua scene ứng viên, các bản Recovery, backup và ảnh review.
