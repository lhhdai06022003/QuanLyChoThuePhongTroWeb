using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyChoThuePhongTroWeb.Domain.Entities;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Configurations
{
    public class PhieuChiConfiguration : IEntityTypeConfiguration<PhieuChi>
    {
        public void Configure(EntityTypeBuilder<PhieuChi> builder)
        {
            builder.Property(p => p.MaPhieu)
                .IsRequired();

            builder.Property(p => p.SoTien)
                .HasPrecision(18, 2);

            builder.Property(p => p.NoiDung)
                .IsRequired()
                .HasMaxLength(500);

            builder.HasOne(p => p.ChiNhanh)
                .WithMany()
                .HasForeignKey(p => p.ChiNhanhId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.PhongTro)
                .WithMany()
                .HasForeignKey(p => p.PhongTroId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.YeuCauSuCo)
                .WithMany()
                .HasForeignKey(p => p.YeuCauSuCoId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.NguoiTao)
                .WithMany()
                .HasForeignKey(p => p.NguoiTaoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.NguoiSua)
                .WithMany()
                .HasForeignKey(p => p.NguoiSuaId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.NguoiHuy)
                .WithMany()
                .HasForeignKey(p => p.NguoiHuyId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // Báo cáo theo tháng lọc theo chi nhánh rồi khoảng ngày chi.
            builder.HasIndex(p => new { p.ChiNhanhId, p.NgayChi });

            // Mỗi sự cố tối đa một phiếu chi còn hiệu lực; hủy phiếu thì được ghi lại.
            builder.HasIndex(p => p.YeuCauSuCoId)
                .IsUnique()
                .HasFilter("\"YeuCauSuCoId\" IS NOT NULL AND \"IsDeleted\" = false");

            builder.ToTable(table =>
            {
                table.HasCheckConstraint("CK_PhieuChi_SoTien", "\"SoTien\" > 0");
            });
        }
    }
}
