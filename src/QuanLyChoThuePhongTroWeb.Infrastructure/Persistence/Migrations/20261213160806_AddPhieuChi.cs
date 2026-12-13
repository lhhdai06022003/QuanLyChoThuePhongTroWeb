using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPhieuChi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "phieu_chi",
                columns: table => new
                {
                    PhieuChiId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaPhieu = table.Column<string>(type: "text", nullable: false),
                    ChiNhanhId = table.Column<int>(type: "integer", nullable: false),
                    PhongTroId = table.Column<int>(type: "integer", nullable: true),
                    DanhMuc = table.Column<int>(type: "integer", nullable: false),
                    SoTien = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    NgayChi = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NoiDung = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    HinhThucChi = table.Column<int>(type: "integer", nullable: false),
                    AnhChungTuUrl = table.Column<string>(type: "text", nullable: true),
                    AnhChungTuPublicId = table.Column<string>(type: "text", nullable: true),
                    YeuCauSuCoId = table.Column<int>(type: "integer", nullable: true),
                    NguoiTaoId = table.Column<int>(type: "integer", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NguoiSuaId = table.Column<int>(type: "integer", nullable: true),
                    NgaySua = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LyDoSua = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    NguoiHuyId = table.Column<int>(type: "integer", nullable: true),
                    NgayHuy = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LyDoHuy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phieu_chi", x => x.PhieuChiId);
                    table.CheckConstraint("CK_PhieuChi_SoTien", "\"SoTien\" > 0");
                    table.ForeignKey(
                        name: "FK_phieu_chi_chi_nhanh_ChiNhanhId",
                        column: x => x.ChiNhanhId,
                        principalTable: "chi_nhanh",
                        principalColumn: "ChiNhanhId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phieu_chi_nguoi_dung_NguoiHuyId",
                        column: x => x.NguoiHuyId,
                        principalTable: "nguoi_dung",
                        principalColumn: "NguoiDungId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phieu_chi_nguoi_dung_NguoiSuaId",
                        column: x => x.NguoiSuaId,
                        principalTable: "nguoi_dung",
                        principalColumn: "NguoiDungId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phieu_chi_nguoi_dung_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "nguoi_dung",
                        principalColumn: "NguoiDungId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phieu_chi_phong_tro_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "phong_tro",
                        principalColumn: "PhongTroId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phieu_chi_yeu_cau_su_co_YeuCauSuCoId",
                        column: x => x.YeuCauSuCoId,
                        principalTable: "yeu_cau_su_co",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_phieu_chi_ChiNhanhId_NgayChi",
                table: "phieu_chi",
                columns: new[] { "ChiNhanhId", "NgayChi" });

            migrationBuilder.CreateIndex(
                name: "IX_phieu_chi_NguoiHuyId",
                table: "phieu_chi",
                column: "NguoiHuyId");

            migrationBuilder.CreateIndex(
                name: "IX_phieu_chi_NguoiSuaId",
                table: "phieu_chi",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_phieu_chi_NguoiTaoId",
                table: "phieu_chi",
                column: "NguoiTaoId");

            migrationBuilder.CreateIndex(
                name: "IX_phieu_chi_PhongTroId",
                table: "phieu_chi",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_phieu_chi_YeuCauSuCoId",
                table: "phieu_chi",
                column: "YeuCauSuCoId",
                unique: true,
                filter: "\"YeuCauSuCoId\" IS NOT NULL AND \"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "phieu_chi");
        }
    }
}
