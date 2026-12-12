using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;

namespace t12
{
    public partial class Form1 : Form
    {
        private readonly DataGridView bangSinhVien;
        private bool dangXuLy;

        public Form1()
        {
            InitializeComponent();

            bangSinhVien = Controls.Find("dataGridView1", true)
                .OfType<DataGridView>()
                .FirstOrDefault() ?? TaoBangSinhVien();

            bangSinhVien.ReadOnly = true;
            bangSinhVien.AutoGenerateColumns = true;
            bangSinhVien.AllowUserToAddRows = false;
            bangSinhVien.AllowUserToDeleteRows = false;
            bangSinhVien.MultiSelect = false;
            bangSinhVien.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            bangSinhVien.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            bangSinhVien.CurrentCellChanged += BangSinhVien_CurrentCellChanged;

            GanNut(button1, "Thêm", btnThem_Click);
            GanNut(button2, "Sửa", btnSua_Click);
            GanNut(button3, "Xóa", btnXoa_Click);
            GanNut(button4, "Tải lại danh sách", btnTaiDanhSach_Click);
            GanNut(button5, "Lọc SV đạt", btnLocDat_Click);

            Load -= Form1_Load;
            Load += Form1_Load;
        }

        private DataGridView TaoBangSinhVien()
        {
            var bang = new DataGridView
            {
                Name = "dataGridView1",
                Dock = DockStyle.Bottom,
                Height = 200
            };

            Controls.Add(bang);
            return bang;
        }

        private void GanNut(Button nut, string chu, EventHandler xuLy)
        {
            nut.Text = chu;
            nut.Click -= xuLy;
            nut.Click += xuLy;
        }

        private async void Form1_Load(object? sender, EventArgs e)
        {
            await ThucHienAsync(() => TaiDanhSachAsync());
        }

        private async void btnTaiDanhSach_Click(object? sender, EventArgs e)
        {
            await ThucHienAsync(() => TaiDanhSachAsync());
        }

        private async void btnLocDat_Click(object? sender, EventArgs e)
        {
            await ThucHienAsync(() => TaiDanhSachAsync(chiLaySinhVienDat: true));
        }

        private async Task TaiDanhSachAsync(bool chiLaySinhVienDat = false)
        {
            using var db = new AppDbContext();

            var truyVan = db.Students.AsNoTracking();

            if (chiLaySinhVienDat)
            {
                truyVan = truyVan
                    .Where(sv => sv.Grade >= 5)
                    .OrderByDescending(sv => sv.Grade);
            }
            else
            {
                truyVan = truyVan.OrderBy(sv => sv.Id);
            }

            var danhSach = await truyVan.ToListAsync();

            bangSinhVien.DataSource = danhSach;
            bangSinhVien.CurrentCell = null;
            txtHoTen.Clear();
            txtDiem.Clear();

            Text = chiLaySinhVienDat
                ? $"Sinh viên đạt: {danhSach.Count}"
                : $"Tổng số sinh viên: {danhSach.Count}";
        }

        private void BangSinhVien_CurrentCellChanged(object? sender, EventArgs e)
        {
            if (bangSinhVien.CurrentRow?.DataBoundItem is Student sv)
            {
                txtHoTen.Text = sv.FullName;
                txtDiem.Text = sv.Grade.ToString(CultureInfo.CurrentCulture);
            }
        }

        private async void btnThem_Click(object? sender, EventArgs e)
        {
            await ThucHienAsync(async () =>
            {
                if (!DocThongTin(out string hoTen, out double diem))
                    return;

                using var db = new AppDbContext();

                db.Students.Add(new Student
                {
                    FullName = hoTen,
                    Grade = diem
                });

                await db.SaveChangesAsync();
                await TaiDanhSachAsync();
            });
        }

        private async void btnSua_Click(object? sender, EventArgs e)
        {
            await ThucHienAsync(async () =>
            {
                if (bangSinhVien.CurrentRow?.DataBoundItem is not Student dongChon)
                {
                    MessageBox.Show("Chọn sinh viên cần sửa trong bảng.");
                    return;
                }

                if (!DocThongTin(out string hoTen, out double diem))
                    return;

                using var db = new AppDbContext();
                var sv = await db.Students.FindAsync(dongChon.Id);

                if (sv == null)
                {
                    MessageBox.Show("Không tìm thấy sinh viên này.");
                    await TaiDanhSachAsync();
                    return;
                }

                sv.FullName = hoTen;
                sv.Grade = diem;

                await db.SaveChangesAsync();
                await TaiDanhSachAsync();
            });
        }

        private async void btnXoa_Click(object? sender, EventArgs e)
        {
            await ThucHienAsync(async () =>
            {
                if (bangSinhVien.CurrentRow?.DataBoundItem is not Student dongChon)
                {
                    MessageBox.Show("Chọn sinh viên cần xóa trong bảng.");
                    return;
                }

                var traLoi = MessageBox.Show(
                    this,
                    $"Xóa sinh viên {dongChon.FullName}?",
                    "Xác nhận xóa",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (traLoi != DialogResult.Yes)
                    return;

                using var db = new AppDbContext();
                var sv = await db.Students.FindAsync(dongChon.Id);

                if (sv != null)
                {
                    db.Students.Remove(sv);
                    await db.SaveChangesAsync();
                }

                await TaiDanhSachAsync();
            });
        }

        private bool DocThongTin(out string hoTen, out double diem)
        {
            hoTen = txtHoTen.Text.Trim();
            diem = 0;

            if (hoTen.Length == 0)
            {
                MessageBox.Show("Hãy nhập họ tên.");
                txtHoTen.Focus();
                return false;
            }

            string diemNhap = txtDiem.Text.Trim().Replace(',', '.');

            if (!double.TryParse(diemNhap, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out diem)
                || !(diem >= 0 && diem <= 10))
            {
                MessageBox.Show("Hãy nhập điểm từ 0 đến 10, ví dụ 8.5.");
                txtDiem.Focus();
                return false;
            }

            return true;
        }

        private async Task ThucHienAsync(Func<Task> thaoTac)
        {
            if (dangXuLy)
                return;

            dangXuLy = true;

            try
            {
                await thaoTac();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Lỗi thao tác dữ liệu");
            }
            finally
            {
                dangXuLy = false;
            }
        }
    }
}