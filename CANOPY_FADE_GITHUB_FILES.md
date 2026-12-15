# Danh mục GitHub cho Map_Development

Danh mục lấy từ phụ thuộc đệ quy của scene chính trong Unity, kèm các file .meta, script thiết lập Canopy Fade và thiết lập project cần thiết.
Chỉ chọn những đường dẫn dưới đây còn thiếu hoặc có thay đổi mà nhóm cần ở branch tích hợp. Kiểm tra diff của file đã theo dõi trước khi stage.

- Tổng số: 433 đường dẫn, gồm 147 file chưa được Git theo dõi, 6 file đã theo dõi có thay đổi và 280 file đã có, không đổi.
- Không chọn Map.unity, scene ứng viên, scene kiểm thử, Assets/_Recovery, Library, Temp, Logs, ảnh review, crash dump hoặc backup. Map.unity vốn đang hiện là modified trong git status và nằm ngoài danh mục này.
- Giữ nguyên tên file .meta. Các cấu hình Packages và ProjectSettings có sẵn trên branch đích thì không cần đưa lại.

Unity và Git dùng cách viết hoa khác nhau ở các đường dẫn dưới đây. Danh mục dùng chính tả trong Git; kiểm tra khi checkout trên hệ thống phân biệt hoa thường.

- Unity: `Assets/Sprites/Water/Water.png` · Git: `Assets/Sprites/Water/water.png`
- Unity: `Assets/Sprites/Water/Water.png.meta` · Git: `Assets/Sprites/Water/water.png.meta`

## File chưa được Git theo dõi

### Atlas môi trường của map

- `Assets/MapDevelopmentLandscape.meta`
- `Assets/MapDevelopmentLandscape/Dirt Trails 1.png`
- `Assets/MapDevelopmentLandscape/Dirt Trails 1.png.meta`
- `Assets/MapDevelopmentLandscape/Faint Trails 1.png`
- `Assets/MapDevelopmentLandscape/Faint Trails 1.png.meta`
- `Assets/MapDevelopmentLandscape/Final Polish - Expanded Sand Color.png`
- `Assets/MapDevelopmentLandscape/Final Polish - Expanded Sand Color.png.meta`
- `Assets/MapDevelopmentLandscape/Final Polish - Original Sand Color.png`
- `Assets/MapDevelopmentLandscape/Final Polish - Original Sand Color.png.meta`
- `Assets/MapDevelopmentLandscape/Forest Soil and Wet Ground 1.png`
- `Assets/MapDevelopmentLandscape/Forest Soil and Wet Ground 1.png.meta`
- `Assets/MapDevelopmentLandscape/Forest Soil and Wet Ground 2.png`
- `Assets/MapDevelopmentLandscape/Forest Soil and Wet Ground 2.png.meta`
- `Assets/MapDevelopmentLandscape/Marsh Pools and Banks 1.png`
- `Assets/MapDevelopmentLandscape/Marsh Pools and Banks 1.png.meta`
- `Assets/MapDevelopmentLandscape/Reclaimed Woodland Soil 1.png`
- `Assets/MapDevelopmentLandscape/Reclaimed Woodland Soil 1.png.meta`
- `Assets/MapDevelopmentLandscape/Sea Surface Grade and Wash 1.png`
- `Assets/MapDevelopmentLandscape/Sea Surface Grade and Wash 1.png.meta`
- `Assets/MapDevelopmentLandscape/Swamp Seep and Root Contacts.png`
- `Assets/MapDevelopmentLandscape/Swamp Seep and Root Contacts.png.meta`
- `Assets/MapDevelopmentLandscape/Wetland and Shore Props.png`
- `Assets/MapDevelopmentLandscape/Wetland and Shore Props.png.meta`
- `Assets/MapDevelopmentLandscape/Woodland Pond Banks 1.png`
- `Assets/MapDevelopmentLandscape/Woodland Pond Banks 1.png.meta`

### Nước biển và nước nội địa

- `Assets/Sprites/Water/CausticSubGraph.shadersubgraph`
- `Assets/Sprites/Water/CausticSubGraph.shadersubgraph.meta`
- `Assets/Sprites/Water/CausticTexture.png`
- `Assets/Sprites/Water/CausticTexture.png.meta`
- `Assets/Sprites/Water/CausticTextureHighlights.png`
- `Assets/Sprites/Water/CausticTextureHighlights.png.meta`
- `Assets/Sprites/Water/FoamSubGraph.shadersubgraph`
- `Assets/Sprites/Water/FoamSubGraph.shadersubgraph.meta`
- `Assets/Sprites/Water/GeneratedHeightMap.png`
- `Assets/Sprites/Water/GeneratedHeightMap.png.meta`
- `Assets/Sprites/Water/SpecularSubGraph.shadersubgraph`
- `Assets/Sprites/Water/SpecularSubGraph.shadersubgraph.meta`
- `Assets/Sprites/Water/WaterMaterialNew.mat`
- `Assets/Sprites/Water/WaterMaterialNew.mat.meta`
- `Assets/Sprites/Water/WaterShader.shadergraph`
- `Assets/Sprites/Water/WaterShader.shadergraph.meta`
- `Assets/Sprites/Water/WaterTile 1.asset`
- `Assets/Sprites/Water/WaterTile 1.asset.meta`
- `Assets/Sprites/Water/WaterTile.asset`
- `Assets/Sprites/Water/WaterTile.asset.meta`
- `Assets/Sprites/Water/WaterTiles.png`
- `Assets/Sprites/Water/WaterTiles.png.meta`
- `Assets/Sprites/Water/Water_Tiles 2 copy.png`
- `Assets/Sprites/Water/Water_Tiles 2 copy.png.meta`
- `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6.meta`
- `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaDepthPreview.shadergraph`
- `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaDepthPreview.shadergraph.meta`
- `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaHeightMap.png`
- `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaHeightMap.png.meta`
- `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaWaterMaterial.mat`
- `Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6/SeaWaterMaterial.mat.meta`

### Scene chính

- `Assets/Scenes/Map_Development.unity`
- `Assets/Scenes/Map_Development.unity.meta`

### Script và metadata

- `Assets/Editor/CanopyFadeAuthoring.cs`
- `Assets/Editor/CanopyFadeAuthoring.cs.meta`
- `Assets/Scripts/CanopyFadeController.cs`
- `Assets/Scripts/CanopyFadeController.cs.meta`
- `Assets/Scripts/WaterHeightmapGenerator.cs`
- `Assets/Scripts/WaterHeightmapGenerator.cs.meta`

### Sprite, tile và thư mục asset

- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp.png`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp.png.meta`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_0.asset`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_0.asset.meta`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_1.asset`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_1.asset.meta`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_2.asset`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_2.asset.meta`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_3.asset`
- `Assets/Sprites/Decoration/Gemini_Generated_Image_pk76spk76spk76sp_3.asset.meta`
- `Assets/Sprites/Decoration/log_01.png`
- `Assets/Sprites/Decoration/log_01.png.meta`
- `Assets/Sprites/Decoration/stump_01.png`
- `Assets/Sprites/Decoration/stump_01.png.meta`
- `Assets/Sprites/Decoration/stump_02.png`
- `Assets/Sprites/Decoration/stump_02.png.meta`
- `Assets/Sprites/Decoration/stump_03.png`
- `Assets/Sprites/Decoration/stump_03.png.meta`
- `Assets/Sprites/Decoration/stump_04.png`
- `Assets/Sprites/Decoration/stump_04.png.meta`
- `Assets/Sprites/Decoration/trunk_01.png`
- `Assets/Sprites/Decoration/trunk_01.png.meta`
- `Assets/Sprites/Decoration/trunk_02.png`
- `Assets/Sprites/Decoration/trunk_02.png.meta`
- `Assets/Sprites/Decoration/trunk_03.png`
- `Assets/Sprites/Decoration/trunk_03.png.meta`
- `Assets/Sprites/GaussianBlurSubShader.meta`
- `Assets/Sprites/GaussianBlurSubShader/GaussianBlur.cginc`
- `Assets/Sprites/GaussianBlurSubShader/GaussianBlur.cginc.meta`
- `Assets/Sprites/GaussianBlurSubShader/GaussianBlurSubShader.shadersubgraph`
- `Assets/Sprites/GaussianBlurSubShader/GaussianBlurSubShader.shadersubgraph.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5.png`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5.png.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_0.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_0.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_1.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_1.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_10.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_10.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_11.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_11.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_13.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_13.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_14.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_14.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_15.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_15.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_16.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_16.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_17.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_17.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_18.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_18.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_2.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_2.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_20.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_20.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_21.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_21.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_27.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_27.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_28.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_28.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_3.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_3.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_4.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_4.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_5.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_5.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_6.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_6.asset.meta`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_7.asset`
- `Assets/Sprites/Roads/Gemini_Generated_Image_2dx5fc2dx5fc2dx5_7.asset.meta`
- `Assets/Sprites/Sand.meta`
- `Assets/Sprites/Sand/BeachSandTexture.asset`
- `Assets/Sprites/Sand/BeachSandTexture.asset.meta`
- `Assets/Sprites/Sand/BeachSandTexture.png`
- `Assets/Sprites/Sand/BeachSandTexture.png.meta`
- `Assets/Sprites/Swamp.meta`
- `Assets/Sprites/Swamp/Swamp_Trees.png`
- `Assets/Sprites/Swamp/Swamp_Trees.png.meta`

### Tài liệu

- `CANOPY_FADE_GITHUB_FILES.md`
- `CANOPY_FADE_HANDOFF.md`

## File đã theo dõi có thay đổi

### Nước biển và nước nội địa

- `Assets/Sprites/Water.meta`
- `Assets/Sprites/Water/water.png`
- `Assets/Sprites/Water/water.png.meta`

### Packages và thiết lập project

- `Packages/manifest.json`
- `Packages/packages-lock.json`

### Sprite, tile và thư mục asset

- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc.png.meta`

## File đã theo dõi, không đổi

### Packages và thiết lập project

- `ProjectSettings/Physics2DSettings.asset`
- `ProjectSettings/ProjectVersion.txt`
- `ProjectSettings/TagManager.asset`

### Scene chính

- `Assets/Scenes.meta`

### Script và metadata

- `Assets/Editor.meta`
- `Assets/Scripts.meta`

### Sprite, tile và thư mục asset

- `Assets/Sprites.meta`
- `Assets/Sprites/BaseHouse.meta`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4.png`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4.png.meta`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_0.asset`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_0.asset.meta`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_2.asset`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_2.asset.meta`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_5.asset`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_5.asset.meta`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_7.asset`
- `Assets/Sprites/BaseHouse/Gemini_Generated_Image_xmg4imxmg4imxmg4_7.asset.meta`
- `Assets/Sprites/Buildings.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z.png`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z.png.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_0.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_0.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_1.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_1.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_10.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_10.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_11.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_11.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_12.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_12.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_13.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_13.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_15.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_15.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_16.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_16.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_17.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_17.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_18.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_18.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_19.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_19.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_2.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_2.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_21.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_21.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_22.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_22.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_23.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_23.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_5.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_5.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_6.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_6.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_7.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_7.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_8.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_8.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_9.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z_9.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk.png`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk.png.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_0 1.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_0 1.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_0.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_0.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_1.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_1.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_2.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_2.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_3.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_ifdktvifdktvifdk_3.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9.png`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9.png.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9_12.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9_12.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9_14.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9_14.asset.meta`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9_7.asset`
- `Assets/Sprites/Buildings/Gemini_Generated_Image_rbc99urbc99urbc9_7.asset.meta`
- `Assets/Sprites/Decoration.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc.png`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_0.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_0.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_1.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_1.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_10 1.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_10 1.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_10.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_10.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_11.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_11.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_12.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_12.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_13 1.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_13 1.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_13.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_13.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_14 1.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_14 1.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_14.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_14.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_2.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_2.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_6.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_6.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_7.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_7.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_8.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_8.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_9 1.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_9 1.asset.meta`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_9.asset`
- `Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc_9.asset.meta`
- `Assets/Sprites/Roads.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_0.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_0.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_1.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_1.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_10.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_10.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_11.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_11.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_14.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_14.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_16.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_16.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_17.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_17.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_18.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_18.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_19.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_19.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_2.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_2.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_24.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_24.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_25.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_25.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_26.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_26.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_27.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_27.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_29.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_29.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_3.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_3.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_31.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_31.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_35.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_35.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_38.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_38.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_42.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_42.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_45.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_45.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_52.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_52.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_56.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_56.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_58.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_58.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_8.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_8.asset.meta`
- `Assets/Sprites/Roads/TX Tileset Grass_9.asset`
- `Assets/Sprites/Roads/TX Tileset Grass_9.asset.meta`
- `Assets/Sprites/Terrain.meta`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_0.asset`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_0.asset.meta`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_1.asset`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_1.asset.meta`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_2.asset`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_2.asset.meta`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_6.asset`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_6.asset.meta`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_7.asset`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_7.asset.meta`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_8.asset`
- `Assets/Sprites/Terrain/Bộ sprite tán cây rừng đa sắc_8.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass.png`
- `Assets/Sprites/Terrain/TX Tileset Grass.png.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_0.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_0.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_1.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_1.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_10.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_10.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_12.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_12.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_14.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_14.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_16.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_16.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_17.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_17.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_18.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_18.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_2.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_2.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_20.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_20.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_21.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_21.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_25.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_25.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_29.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_29.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_31.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_31.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_32.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_32.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_33.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_33.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_34.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_34.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_36.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_36.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_39.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_39.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_40.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_40.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_42.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_42.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_43.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_43.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_44.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_44.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_45.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_45.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_46.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_46.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_47.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_47.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_49.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_49.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_50.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_50.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_51.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_51.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_52.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_52.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_53.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_53.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_54.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_54.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_55.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_55.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_56.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_56.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_57.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_57.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_58.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_58.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_59.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_59.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_60.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_60.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_61.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_61.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_8.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_8.asset.meta`
- `Assets/Sprites/Terrain/TX Tileset Grass_9.asset`
- `Assets/Sprites/Terrain/TX Tileset Grass_9.asset.meta`
- `Assets/Sprites/Walls.meta`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc.png`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc.png.meta`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc_27.asset`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc_27.asset.meta`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc_34.asset`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc_34.asset.meta`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc_35.asset`
- `Assets/Sprites/Walls/Gemini_Generated_Image_afmc0vafmc0vafmc_35.asset.meta`
- `Assets/Sprites/Walls/Gemini_Generated_Image_r2z2u1r2z2u1r2z2.png`
- `Assets/Sprites/Walls/Gemini_Generated_Image_r2z2u1r2z2u1r2z2.png.meta`
- `Assets/Sprites/Walls/Gemini_Generated_Image_r2z2u1r2z2u1r2z2_23.asset`
- `Assets/Sprites/Walls/Gemini_Generated_Image_r2z2u1r2z2u1r2z2_23.asset.meta`
- `Assets/Sprites/Walls/Gemini_Generated_Image_r2z2u1r2z2u1r2z2_6.asset`
- `Assets/Sprites/Walls/Gemini_Generated_Image_r2z2u1r2z2u1r2z2_6.asset.meta`

