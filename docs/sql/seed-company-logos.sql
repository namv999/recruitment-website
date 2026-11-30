/*
  Assign the supplied demo logos to existing company rows by a distinctive name fragment.
  Safe to rerun. Run after the target companies exist in dbo.companies.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.companies', N'U') IS NULL
BEGIN
    ;THROW 50110, 'The dbo.companies table does not exist.', 1;
END;

DECLARE @Now DATETIME2(7) = SYSDATETIME();
DECLARE @CompanyLogos TABLE(name_fragment NVARCHAR(150) NOT NULL, logo_file NVARCHAR(180) NOT NULL);
INSERT @CompanyLogos VALUES
(N'An Tâm Công Nghệ',N'logo_an_tam_cong_nghe_512.png'),
(N'Biển Xanh',N'logo_bien_xanh_512.png'),
(N'Cánh Diều',N'logo_canh_dieu_512.png'),
(N'Cơ Khí Chính Xác Đông Á',N'logo_co_khi_chinh_xac_dong_a_512.png'),
(N'Công Nghệ Lạc Việt',N'logo_cong_nghe_lac_viet_512.png'),
(N'Đào Tạo Kỹ Năng Tương Lai',N'logo_dao_tao_ky_nang_tuong_lai_512.png'),
(N'Đầu Tư Tài Chính An Phú',N'logo_dau_tu_tai_chinh_an_phu_512.png'),
(N'Dịch Vụ Hành Chính Bình An',N'logo_dich_vu_hanh_chinh_binh_an_512.png'),
(N'Dược Phẩm Nhân Tâm',N'logo_duoc_pham_nhan_tam_512.png'),
(N'Giải Pháp Phần Mềm Đại Nam',N'logo_giai_phap_phan_mem_dai_nam_512.png'),
(N'Giáo Dục Ánh Sao',N'logo_giao_duc_anh_sao_512.png'),
(N'Hạt Giống Số',N'logo_hat_giong_so_512.png'),
(N'Kế Toán Kiểm Toán Thịnh Phát',N'logo_ke_toan_kiem_toan_thinh_phat_512.png'),
(N'Kết Nối Việt',N'logo_ket_noi_viet_512.png'),
(N'Mây Tre',N'logo_may_tre_512.png'),
(N'Mekong Số',N'logo_mekong_so_512.png'),
(N'Phân Phối Tân Hưng',N'logo_phan_phoi_tan_hung_512.png'),
(N'Quảng Cáo Ánh Dương',N'logo_quang_cao_anh_duong_512.png'),
(N'Sản Xuất Bao Bì Xanh Việt',N'logo_san_xuat_bao_bi_xanh_viet_512.png'),
(N'Sao Việt',N'logo_sao_viet_512.png'),
(N'Studio Cánh Buồm',N'logo_studio_canh_buom_512.png'),
(N'Thiết Kế Sáng Tạo Hoa Mai',N'logo_thiet_ke_sang_tao_hoa_mai_512.png'),
(N'Thương Mại Phương Nam',N'logo_thuong_mai_phuong_nam_512.png'),
(N'Truyền Thông Sao Mai',N'logo_truyen_thong_sao_mai_512.png'),
(N'Tư Vấn Nhân Lực Việt Tín',N'logo_tu_van_nhan_luc_viet_tin_512.png'),
(N'Vận Tải Logistics Đại Dương',N'logo_van_tai_logistics_dai_duong_512.png'),
(N'Xuất Nhập Khẩu Hải Long',N'logo_xuat_nhap_khau_hai_long_512.png'),
(N'Y Tế Hồng An',N'logo_y_te_hong_an_512.png');

BEGIN TRANSACTION;

UPDATE c SET logo_url=CONCAT(N'~/Content/uploads/logos/',l.logo_file), updated_at=@Now
FROM dbo.companies c
JOIN @CompanyLogos l ON c.name LIKE N'%' + l.name_fragment + N'%';

COMMIT TRANSACTION;
