# Unity Save Baseline

Báo cáo chỉ áp dụng cho ba tệp bằng chứng có SHA-256 được ghi trong `unity-save-baseline.json`.

- Strict Comparison trước khi mở Scene: PASS.
- Strict Comparison sau khi Unity lưu: FAIL. Hai giá trị 2.5 và 2.5000002 có bit Float32 khác nhau, lần lượt là 0x40200000 và 0x40200001.
- Unity Save Baseline Verification: PASS. Hai phép so sánh sau lưu đều khớp chính xác 55 dòng của CSV độc lập và hai khác biệt biểu diễn mặc định của WaterManager. Không phát hiện khác biệt ngoài danh sách.

## Kế hoạch Bake Preview

Tách bước lập đối chứng lưu Scene khỏi bước bake. Dùng đường dẫn Preview và chẩn đoán duy nhất. Có thể đề xuất dùng bản sau lưu đã xác minh làm nguồn cho Preview bằng sao chép nguyên byte, sau khi được xác nhận riêng. Baseline này không tự cấp quyền chấp nhận bất kỳ sai khác nào ở lần lưu mới.

Lưu ảnh chụp byte ngay trước bake và sau khi lưu Preview. Đối chiếu nghiêm ngặt hai ảnh chụp đó, chỉ chấp nhận các thay đổi đã được cấp phép trên WaterManager và Material của TM_Sae. Đối chiếu riêng Map gốc với nguồn chưa bake để ghi nhận phần thay đổi do lưu Unity. Mọi thay đổi mới trong lần lưu sau bake phải được ghi lại và làm dừng quy trình, kể cả khi chúng có cùng cặp Float32 với Baseline.

Quy trình hiện tại có đường dẫn chẩn đoán cố định và dừng trước bake vì yêu cầu Strict Comparison đạt sau lần lưu chưa bake. Cần tách lại bước điều phối, không cần đổi bộ so sánh, thuật toán Depth Texture hay shader. Chỉ mở Preview để kiểm tra trực quan sau khi các cổng kiểm tra đạt. Map.unity chính thức không thuộc đích ghi.
