using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using QuanLyGiuXe.Services;
namespace QuanLyGiuXe.Views
{
    /// <summary>
    /// Interaction logic for QuanLyThe.xaml
    /// </summary>
    public partial class QuanLyThe : Window
    {
        SerialPort port;
        public QuanLyThe()
        {
            InitializeComponent();
            var rfid = RFIDService.Instance;
            rfid.OnCardScanned += (uid) =>
            {
                Dispatcher.Invoke(() =>
                {
                    txtUID.Text = uid;
                });
            };
        }


        private async void SaveCard(object sender, RoutedEventArgs e)
        {
            string uid = RFIDService.ChuanHoaUID(txtUID.Text);
            string bienSo = txtBienSo.Text;

            // ✅ Check loại thẻ
            if (cbLoaiThe.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn loại thẻ");
                return;
            }

            string loaiThe = (cbLoaiThe.SelectedItem as ComboBoxItem).Content.ToString();

            // ✅ Validate input
            if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(bienSo))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin");
                return;
            }

            try
            {
                // Use centralized DatabaseService which handles connection selection and diagnostics
                var db = new DatabaseService();

                // Check existing
                if (db.CheckCardExists(uid))
                {
                    MessageBox.Show("UID đã tồn tại!");
                    return;
                }

                // Insert
                db.ThemThe(uid, bienSo, loaiThe);

                MessageBox.Show("Đăng ký thẻ thành công");

                // Reset form
                txtUID.Clear();
                txtBienSo.Clear();
                cbLoaiThe.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi lưu thẻ: " + ex.Message);
            }
        }
    }
}
