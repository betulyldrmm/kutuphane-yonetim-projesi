
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;

namespace WinFormsApp3
{
    // Designer’in ilk tip olarak Form1’i gormesi icin bos parcali tanim
    public partial class Form1 { }

    public enum Role
    {
        Student,
        Staff,
        Admin
    }

    public enum LoanStatus
    {
        Pending,
        Approved,
        Delivered,
        Returned
    }

    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string StudentNumber { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public Role Role { get; set; } = Role.Student;

        public string RoleLabel => Role switch
        {
            Role.Student => "Ogrenci",
            Role.Staff => "Personel",
            Role.Admin => "Yonetici",
            _ => "Bilinmiyor"
        };
    }

    public class Book
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Shelf { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public int Stock { get; set; }
        public int BorrowedCount { get; set; }
    }

    public class LoanRequest
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Book Book { get; set; } = new Book();
        public Guid BookId { get; set; }
        public User Student { get; set; } = new User();
        public Guid StudentId { get; set; }
        public LoanStatus Status { get; set; } = LoanStatus.Pending;
        public DateTime RequestDate { get; set; } = DateTime.Now;
        public DateTime? DeliveredAt { get; set; }
        public DateTime? ReturnedAt { get; set; }

        public bool IsLate(DateTime now, int dueDays)
        {
            if (ReturnedAt.HasValue || DeliveredAt == null)
            {
                return false;
            }

            return DeliveredAt.Value.AddDays(dueDays) < now;
        }

        public string StatusLabel(DateTime now, int dueDays)
        {
            if (IsLate(now, dueDays))
            {
                return "Gecikmis";
            }

            return Status switch
            {
                LoanStatus.Pending => "Beklemede",
                LoanStatus.Approved => "Onaylandi",
                LoanStatus.Delivered => "Teslim Edildi",
                LoanStatus.Returned => "Iade Edildi",
                _ => "Bilinmiyor"
            };
        }
    }

    public class LibraryStore
    {
        public const int DefaultDueDays = 14;

        public BindingList<User> Users { get; } = new();
        public BindingList<Book> Books { get; } = new();
        public BindingList<LoanRequest> Loans { get; } = new();

        private static string NormalizeEmail(string email) =>
            email.Trim().ToLowerInvariant();

        public LibraryStore()
        {
            EnsureCreatedAndSeed();
            Reload();
        }

        private void EnsureCreatedAndSeed()
        {
            using var db = new LibraryContext();
            db.Database.EnsureCreated();
            EnsureDefaultUsers(db);

            if (!db.Books.Any())
            {
                var book1 = new Book
                {
                    Title = "Veri Yapilari ve Algoritmalar",
                    Author = "Cormen",
                    Category = "Bilgisayar",
                    Year = 2020,
                    Shelf = "A1",
                    Summary = "Algoritma analizi ve veri yapilari icin basvuru kitabi.",
                    Stock = 4
                };

                var book2 = new Book
                {
                    Title = "Modern Kutuphane Yonetimi",
                    Author = "T. Richards",
                    Category = "Yonetim",
                    Year = 2019,
                    Shelf = "B2",
                    Summary = "Kutuphane surecleri, raporlama ve kullanici deneyimi.",
                    Stock = 2
                };

                var book3 = new Book
                {
                    Title = "Yapay Zeka 101",
                    Author = "A. Kaya",
                    Category = "Bilgisayar",
                    Year = 2022,
                    Shelf = "C3",
                    Summary = "AI ve makine ogrenmesine giris.",
                    Stock = 3
                };

                db.Books.AddRange(book1, book2, book3);

                var student = db.Users.First(u => u.Email.ToLower() == NormalizeEmail("ogrenci@demo.com"));
                db.Loans.Add(new LoanRequest
                {
                    Book = book1,
                    BookId = book1.Id,
                    Student = student,
                    StudentId = student.Id,
                    Status = LoanStatus.Delivered,
                    RequestDate = DateTime.Today.AddDays(-5),
                    DeliveredAt = DateTime.Today.AddDays(-4)
                });

                db.SaveChanges();
            }
        }

        private void EnsureDefaultUsers(LibraryContext db)
        {
            var changed = false;
            changed |= UpsertUser(db,
                email: "admin@demo.com",
                password: "Admin123456",
                name: "Yonetici",
                role: Role.Admin,
                phone: "5551112233");

            changed |= UpsertUser(db,
                email: "personel@demo.com",
                password: "Staff123",
                name: "Kutuphane Personeli",
                role: Role.Staff,
                phone: "5552223344");

            changed |= UpsertUser(db,
                email: "personel2@demo.com",
                password: "Staff456",
                name: "Kutuphane Personeli 2",
                role: Role.Staff,
                phone: "5552223355");

            changed |= UpsertUser(db,
                email: "ogrenci@demo.com",
                password: "Student123",
                name: "Ogrenci Demo",
                role: Role.Student,
                phone: "5553334455",
                studentNumber: "1001");

            if (changed)
            {
                db.SaveChanges();
            }
        }

        private bool UpsertUser(LibraryContext db, string email, string password, string name, Role role, string phone, string studentNumber = "")
        {
            var normalized = NormalizeEmail(email);
            var user = db.Users.FirstOrDefault(u => u.Email.ToLower() == normalized);
            if (user == null)
            {
                db.Users.Add(new User
                {
                    Email = normalized,
                    Password = password,
                    Name = name,
                    Role = role,
                    Phone = phone,
                    StudentNumber = studentNumber
                });
                return true;
            }

            var updated = false;
            if (user.Name != name) { user.Name = name; updated = true; }
            // Password intentionally not overwritten to koru kullanici degisiklikleri.
            if (string.IsNullOrWhiteSpace(user.Password))
            {
                user.Password = password;
                updated = true;
            }
            if (user.Role != role) { user.Role = role; updated = true; }
            if (user.Phone != phone) { user.Phone = phone; updated = true; }
            if (user.StudentNumber != studentNumber && !string.IsNullOrWhiteSpace(studentNumber))
            {
                user.StudentNumber = studentNumber;
                updated = true;
            }
            if (user.Email != normalized) { user.Email = normalized; updated = true; }

            return updated;
        }

        public void Reload()
        {
            using var db = new LibraryContext();

            Users.Clear();
            Books.Clear();
            Loans.Clear();

            foreach (var u in db.Users.AsNoTracking().ToList())
            {
                Users.Add(u);
            }

            foreach (var b in db.Books.AsNoTracking().ToList())
            {
                Books.Add(b);
            }

            var loanItems = db.Loans
                .Include(l => l.Book)
                .Include(l => l.Student)
                .AsNoTracking()
                .ToList();

            foreach (var loan in loanItems)
            {
                Loans.Add(loan);
            }
        }

        public IEnumerable<Book> FilterBooks(string search, string category, string author, string yearText)
        {
            using var db = new LibraryContext();
            var query = db.Books.AsNoTracking().AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(b =>
                    b.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    b.Author.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    b.Category.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(b => b.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(author))
            {
                query = query.Where(b => b.Author.Equals(author, StringComparison.OrdinalIgnoreCase));
            }

            if (int.TryParse(yearText, out var year))
            {
                query = query.Where(b => b.Year == year);
            }

            return query.ToList();
        }

        public User? FindUser(string email, string password)
        {
            using var db = new LibraryContext();
            var normalized = NormalizeEmail(email);
            return db.Users.FirstOrDefault(u =>
                u.Email.ToLower() == normalized &&
                u.Password == password);
        }

        public bool EmailExists(string email)
        {
            using var db = new LibraryContext();
            var normalized = NormalizeEmail(email);
            return db.Users.Any(u => u.Email.ToLower() == normalized);
        }

        public void AddUser(User user)
        {
            using var db = new LibraryContext();
            db.Users.Add(user);
            db.SaveChanges();
            Reload();
        }

        public void UpdateUser(User user)
        {
            using var db = new LibraryContext();
            var existing = db.Users.FirstOrDefault(u => u.Id == user.Id);
            if (existing == null)
            {
                return;
            }

            existing.Name = user.Name;
            existing.Email = user.Email;
            existing.Password = user.Password;
            existing.Phone = user.Phone;
            existing.StudentNumber = user.StudentNumber;
            existing.Role = user.Role;
            db.SaveChanges();
            Reload();
        }

        public void RemoveUser(Guid id)
        {
            using var db = new LibraryContext();
            var existing = db.Users.FirstOrDefault(u => u.Id == id);
            if (existing == null)
            {
                return;
            }

            db.Users.Remove(existing);
            db.SaveChanges();
            Reload();
        }

        public void AddBook(Book book)
        {
            using var db = new LibraryContext();
            db.Books.Add(book);
            db.SaveChanges();
            Reload();
        }

        public void UpdateBook(Book book)
        {
            using var db = new LibraryContext();
            var existing = db.Books.FirstOrDefault(b => b.Id == book.Id);
            if (existing == null)
            {
                return;
            }

            existing.Title = book.Title;
            existing.Author = book.Author;
            existing.Category = book.Category;
            existing.Shelf = book.Shelf;
            existing.Summary = book.Summary;
            existing.Year = book.Year;
            existing.Stock = book.Stock;
            existing.BorrowedCount = book.BorrowedCount;
            db.SaveChanges();
            Reload();
        }

        public void RemoveBook(Guid id)
        {
            using var db = new LibraryContext();
            var existing = db.Books.FirstOrDefault(b => b.Id == id);
            if (existing == null)
            {
                return;
            }

            db.Books.Remove(existing);
            db.SaveChanges();
            Reload();
        }

        public LoanRequest? AddLoanRequest(Guid bookId, Guid studentId)
        {
            using var db = new LibraryContext();
            var book = db.Books.FirstOrDefault(b => b.Id == bookId);
            var student = db.Users.FirstOrDefault(u => u.Id == studentId);
            if (book == null || student == null)
            {
                return null;
            }

            var loan = new LoanRequest
            {
                Book = book,
                BookId = book.Id,
                Student = student,
                StudentId = student.Id,
                Status = LoanStatus.Pending,
                RequestDate = DateTime.Now
            };

            db.Loans.Add(loan);
            db.SaveChanges();
            Reload();
            return Loans.FirstOrDefault(l => l.Id == loan.Id);
        }

        public (bool ok, string message) ApproveLoan(Guid loanId)
        {
            using var db = new LibraryContext();
            var loan = db.Loans.Include(l => l.Book).FirstOrDefault(l => l.Id == loanId);
            if (loan == null)
            {
                return (false, "Talep bulunamadi.");
            }

            if (loan.Status != LoanStatus.Pending)
            {
                return (false, "Sadece beklemede olan talepler onaylanabilir.");
            }

            if (loan.Book.Stock <= 0)
            {
                return (false, "Stok 0 oldugu icin onaylanamiyor.");
            }

            loan.Status = LoanStatus.Approved;
            db.SaveChanges();
            Reload();
            return (true, string.Empty);
        }

        public (bool ok, string message) DeliverLoan(Guid loanId)
        {
            using var db = new LibraryContext();
            var loan = db.Loans.Include(l => l.Book).FirstOrDefault(l => l.Id == loanId);
            if (loan == null)
            {
                return (false, "Talep bulunamadi.");
            }

            if (loan.Status != LoanStatus.Approved)
            {
                return (false, "Teslim icin talep onaylanmis olmalidir.");
            }

            if (loan.Book.Stock <= 0)
            {
                return (false, "Stok 0 oldugu icin teslim edilemiyor.");
            }

            loan.Status = LoanStatus.Delivered;
            loan.DeliveredAt = DateTime.Now;
            loan.Book.Stock -= 1;
            loan.Book.BorrowedCount += 1;
            db.SaveChanges();
            Reload();
            return (true, string.Empty);
        }

        public (bool ok, string message) ReturnLoan(Guid loanId)
        {
            using var db = new LibraryContext();
            var loan = db.Loans.Include(l => l.Book).FirstOrDefault(l => l.Id == loanId);
            if (loan == null)
            {
                return (false, "Talep bulunamadi.");
            }

            if (loan.Status != LoanStatus.Delivered)
            {
                return (false, "Iade islemi sadece teslim edilmis kayitlar icin yapilir.");
            }

            loan.Status = LoanStatus.Returned;
            loan.ReturnedAt = DateTime.Now;
            loan.Book.Stock += 1;
            db.SaveChanges();
            Reload();
            return (true, string.Empty);
        }

        public IEnumerable<string> DistinctCategories() =>
            Books.Select(b => b.Category).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c => c);

        public IEnumerable<string> DistinctAuthors() =>
            Books.Select(b => b.Author).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c => c);

        public IEnumerable<string> DistinctYears() =>
            Books.Select(b => b.Year.ToString()).Distinct().OrderByDescending(y => y);
    }
    public partial class Form1 : Form
    {
        private System.ComponentModel.IContainer? components = null;

        private TabControl tabMain = null!;
        private TabPage tabAuth = null!;
        private TabPage tabStudent = null!;
        private TabPage tabStaff = null!;
        private TabPage tabStaffProfile = null!;
        private TabPage tabStudentProfile = null!;
        private TabPage tabAdminInventory = null!;
        private TabPage tabAdminUsers = null!;
        private TabPage tabAdminOverview = null!;
        private TabPage tabAdminProfile = null!;
        private TabPage tabReports = null!;
        private Label lblCurrentUser = null!;
        private Button btnLogout = null!;
        private GroupBox grpLogin = null!;

        private TextBox txtLoginEmail = null!;
        private TextBox txtLoginPassword = null!;
        private Button btnLogin = null!;
        private Label lblLoginStatus = null!;
        private TextBox txtSearch = null!;
        private ComboBox cmbCategory = null!;
        private ComboBox cmbAuthor = null!;
        private ComboBox cmbYear = null!;
        private DataGridView dgvBooks = null!;
        private DataGridView dgvStudentLoans = null!;
        private Label lblBookTitle = null!;
        private Label lblBookSummary = null!;
        private Label lblBookStock = null!;
        private Label lblBookShelf = null!;
        private Button btnRequestLoan = null!;

        private DataGridView dgvStaffLoans = null!;
        private Label lblSummaryIssued = null!;
        private Label lblSummaryReturned = null!;
        private Label lblSummaryLate = null!;
        private Button btnApprove = null!;
        private Button btnDeliver = null!;
        private Button btnReturn = null!;
        private Button btnRefreshStaff = null!;
        // btnNewBookModal removed; Yeni Kitap butonu modal acacak
        private TextBox txtStaffProfileName = null!;
        private TextBox txtStaffProfileEmail = null!;
        private TextBox txtStaffProfilePhone = null!;
        private TextBox txtStaffProfileCurrent = null!;
        private TextBox txtStaffProfileNew = null!;
        private TextBox txtStaffProfileConfirm = null!;
        private Label lblStaffProfileStatus = null!;
        private Button btnStaffProfileSave = null!;

        private TextBox txtStudentProfileName = null!;
        private TextBox txtStudentProfileEmail = null!;
        private TextBox txtStudentProfilePhone = null!;
        private TextBox txtStudentProfileNumber = null!;
        private TextBox txtStudentProfileCurrent = null!;
        private TextBox txtStudentProfileNew = null!;
        private TextBox txtStudentProfileConfirm = null!;
        private Label lblStudentProfileStatus = null!;
        private Button btnStudentProfileSave = null!;

        private DataGridView dgvAdminBooks = null!;
        private TextBox txtBookTitle = null!;
        private TextBox txtBookAuthor = null!;
        private TextBox txtBookCategory = null!;
        private TextBox txtBookShelf = null!;
        private TextBox txtBookSummary = null!;
        private NumericUpDown numBookYear = null!;
        private NumericUpDown numBookStock = null!;
        private Button btnAddBook = null!;
        private Button btnUpdateBook = null!;
        private Button btnDeleteBook = null!;

        private DataGridView dgvUsers = null!;
        private TextBox txtUserName = null!;
        private TextBox txtUserEmail = null!;
        private TextBox txtUserSearch = null!;
        private TextBox txtUserPassword = null!;
        private TextBox txtUserPhone = null!;
        private ComboBox cmbUserRole = null!;
        private Button btnAddUser = null!;
        private Button btnUpdateRole = null!;
        private Button btnRemoveUser = null!;
        private Button btnNewUser = null!;

        private TextBox txtProfileName = null!;
        private TextBox txtProfileEmail = null!;
        private TextBox txtProfilePhone = null!;
        private TextBox txtProfileCurrentPass = null!;
        private TextBox txtProfileNewPass = null!;
        private TextBox txtProfileConfirm = null!;
        private Label lblProfileStatus = null!;
        private Button btnProfileSave = null!;

        private DataGridView dgvTopBooks = null!;
        private DataGridView dgvLateLoans = null!;
        private Label lblReportDaily = null!;
        private Label lblReportWeekly = null!;
        private Label lblReportMonthly = null!;
        private Label lblReportsInfo = null!;
        private Label lblQuickDaily = null!;
        private Label lblQuickWeekly = null!;
        private Label lblQuickMonthly = null!;

        private readonly LibraryStore _store = new();
        private User? _currentUser;

        public Form1()
        {
            InitializeComponent();
            InitializeData();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            lblCurrentUser = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point),
                Location = new Point(12, 9),
                Text = "Durum Bilgisi"
            };

            btnLogout = new Button
            {
                Text = "Cikis",
                Size = new Size(90, 27),
                Location = new Point(1180, 5),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Visible = false
            };
            btnLogout.Click += BtnLogout_Click;

            tabMain = new TabControl
            {
                Location = new Point(12, 35),
                Size = new Size(1260, 820)
            };

            tabAuth = new TabPage("Giris / Kayit");
            tabStudent = new TabPage("Ogrenci");
            tabStudentProfile = new TabPage("Profil");
            tabStaff = new TabPage("Personel");
            tabStaffProfile = new TabPage("Profil");
            tabAdminInventory = new TabPage("Envanter");
            tabAdminUsers = new TabPage("Kullanicilar");
            tabAdminOverview = new TabPage("Yonetici Ozet");
            tabAdminProfile = new TabPage("Profil");
            tabReports = new TabPage("Raporlar");

            BuildAuthTab();
            BuildStudentTab();
            BuildStudentProfileTab();
            BuildStaffTab();
            BuildStaffProfileTab();
            BuildAdminInventoryTab();
            BuildAdminUsersTab();
            BuildAdminOverviewTab();
            BuildAdminProfileTab();
            BuildReportsTab();

            tabMain.TabPages.Add(tabAuth);

            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1284, 881);
            Controls.Add(lblCurrentUser);
            Controls.Add(btnLogout);
            Controls.Add(tabMain);
            Text = "Akilli Kutuphane";
        }

        private void BuildAuthTab()
        {
            grpLogin = new GroupBox
            {
                Text = "Giris",
                Size = new Size(520, 260)
            };
            var lblEmail = new Label { Text = "E-posta", Location = new Point(26, 50), AutoSize = true };
            txtLoginEmail = new TextBox { Location = new Point(120, 46), Width = 300 };
            var lblPass = new Label { Text = "Sifre", Location = new Point(26, 92), AutoSize = true };
            txtLoginPassword = new TextBox { Location = new Point(120, 88), Width = 300, PasswordChar = '*' };
            btnLogin = new Button { Text = "Giris", Location = new Point(120, 140), Size = new Size(140, 32) };
            btnLogin.Click += BtnLogin_Click;
            var btnRegister = new Button { Text = "Kayit Ol", Location = new Point(280, 140), Size = new Size(140, 32) };
            btnRegister.Click += BtnRegister_Click;
            lblLoginStatus = new Label { AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(26, 190) };
            grpLogin.Controls.AddRange(new Control[] { lblEmail, txtLoginEmail, lblPass, txtLoginPassword, btnLogin, btnRegister, lblLoginStatus });

            CenterControl(grpLogin, tabAuth);
            tabAuth.Resize += (_, _) => CenterControl(grpLogin, tabAuth);
            tabAuth.Controls.Add(grpLogin);
        }

        private void BuildStudentTab()
        {
            var grpSearch = new GroupBox
            {
                Text = "Kitap Arama",
                Location = new Point(10, 10),
                Size = new Size(1220, 120)
            };

            var searchLayout = new TableLayoutPanel
            {
                Location = new Point(12, 22),
                Size = new Size(1190, 70),
                ColumnCount = 5,
                RowCount = 2
            };
            searchLayout.Padding = new Padding(4);
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            searchLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            searchLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

            var lblSearchTitle = new Label { Text = "Hizli Arama", AutoSize = true };
            txtSearch = new TextBox { Width = 240 };
            txtSearch.TextChanged += TxtSearch_TextChanged;

            var lblCategory = new Label { Text = "Kategori", AutoSize = true };
            cmbCategory = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbCategory.SelectedIndexChanged += FilterChanged;

            var lblAuthor = new Label { Text = "Yazar", AutoSize = true };
            cmbAuthor = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbAuthor.SelectedIndexChanged += FilterChanged;

            var lblYear = new Label { Text = "Yil", AutoSize = true };
            cmbYear = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbYear.SelectedIndexChanged += FilterChanged;

            var btnClear = new Button { Text = "Temizle", Size = new Size(100, 27) };
            btnClear.Click += BtnClearFilters_Click;

            searchLayout.Controls.Add(lblSearchTitle, 0, 0);
            searchLayout.Controls.Add(lblCategory, 1, 0);
            searchLayout.Controls.Add(lblAuthor, 2, 0);
            searchLayout.Controls.Add(lblYear, 3, 0);
            searchLayout.Controls.Add(new Label(), 4, 0);

            searchLayout.Controls.Add(txtSearch, 0, 1);
            searchLayout.Controls.Add(cmbCategory, 1, 1);
            searchLayout.Controls.Add(cmbAuthor, 2, 1);
            searchLayout.Controls.Add(cmbYear, 3, 1);
            searchLayout.Controls.Add(btnClear, 4, 1);

            grpSearch.Controls.Add(searchLayout);

            // aşağıdaki bileşenlerin biraz boşlukla ayrılması için
            var searchBottomMargin = grpSearch.Bottom + 10;

            dgvBooks = new DataGridView { Location = new Point(10, searchBottomMargin), Size = new Size(800, 260) };
            ConfigureGrid(dgvBooks);
            dgvBooks.SelectionChanged += DgvBooks_SelectionChanged;

            var panelBook = new Panel
            {
                Location = new Point(830, searchBottomMargin),
                Size = new Size(390, 230),
                BorderStyle = BorderStyle.FixedSingle
            };
            lblBookTitle = new Label { Text = "Kitap Secimi", Location = new Point(10, 10), AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point) };
            lblBookSummary = new Label { Text = "Ozet", Location = new Point(10, 40), Size = new Size(360, 90) };
            lblBookStock = new Label { Text = "Stok: -", Location = new Point(10, 140), AutoSize = true };
            lblBookShelf = new Label { Text = "Raf: -", Location = new Point(10, 165), AutoSize = true };
            panelBook.Controls.AddRange(new Control[] { lblBookTitle, lblBookSummary, lblBookStock, lblBookShelf });

            var buttonTop = panelBook.Bottom + 10;
            btnRequestLoan = new Button
            {
                Text = "Odunc Talebi Gonder",
                Location = new Point(panelBook.Left + panelBook.Width - 190, buttonTop),
                Size = new Size(190, 32)
            };
            btnRequestLoan.Click += BtnRequestLoan_Click;

            var loansTop = buttonTop + btnRequestLoan.Height + 10;
            var grpLoans = new GroupBox { Text = "Talep Takibi", Location = new Point(10, loansTop), Size = new Size(1220, 380) };
            dgvStudentLoans = new DataGridView { Dock = DockStyle.Fill };
            ConfigureGrid(dgvStudentLoans);
            grpLoans.Controls.Add(dgvStudentLoans);

            tabStudent.Controls.Add(grpSearch);
            tabStudent.Controls.Add(dgvBooks);
            tabStudent.Controls.Add(panelBook);
            tabStudent.Controls.Add(btnRequestLoan);
            tabStudent.Controls.Add(grpLoans);
        }

        private void BuildStudentProfileTab()
        {
            var grp = new GroupBox { Text = "Profil (Ogrenci)", Location = new Point(20, 20), Size = new Size(620, 340) };
            var lblName = new Label { Text = "Ad Soyad", Location = new Point(20, 35), AutoSize = true };
            txtStudentProfileName = new TextBox { Location = new Point(170, 32), Width = 280 };
            var lblEmail = new Label { Text = "E-posta", Location = new Point(20, 75), AutoSize = true };
            txtStudentProfileEmail = new TextBox { Location = new Point(170, 72), Width = 280, ReadOnly = true };
            txtStudentProfileEmail.ReadOnly = false;
            var lblPhone = new Label { Text = "Telefon", Location = new Point(20, 115), AutoSize = true };
            txtStudentProfilePhone = new TextBox { Location = new Point(170, 112), Width = 280 };
            var lblNumber = new Label { Text = "Okul Numarasi", Location = new Point(20, 155), AutoSize = true };
            txtStudentProfileNumber = new TextBox { Location = new Point(170, 152), Width = 180, ReadOnly = true };
            var lblCurrent = new Label { Text = "Mevcut Sifre", Location = new Point(20, 195), AutoSize = true };
            txtStudentProfileCurrent = new TextBox { Location = new Point(170, 192), Width = 280, PasswordChar = '*' };
            var lblNew = new Label { Text = "Yeni Sifre", Location = new Point(20, 235), AutoSize = true };
            txtStudentProfileNew = new TextBox { Location = new Point(170, 232), Width = 280, PasswordChar = '*' };
            var lblConfirm = new Label { Text = "Yeni Sifre (Tekrar)", Location = new Point(20, 275), AutoSize = true };
            txtStudentProfileConfirm = new TextBox { Location = new Point(170, 272), Width = 280, PasswordChar = '*' };
            btnStudentProfileSave = new Button { Text = "Profili Kaydet", Location = new Point(470, 270), Size = new Size(120, 30) };
            btnStudentProfileSave.Click += BtnStudentProfileSave_Click;
            lblStudentProfileStatus = new Label { Location = new Point(20, 310), AutoSize = true, ForeColor = Color.Firebrick };

            grp.Controls.AddRange(new Control[]
            {
                lblName, txtStudentProfileName, lblEmail, txtStudentProfileEmail, lblPhone, txtStudentProfilePhone,
                lblNumber, txtStudentProfileNumber,
                lblCurrent, txtStudentProfileCurrent, lblNew, txtStudentProfileNew, lblConfirm, txtStudentProfileConfirm,
                btnStudentProfileSave, lblStudentProfileStatus
            });

            tabStudentProfile.Controls.Add(grp);
        }
        private void BuildStaffTab()
        {
            dgvStaffLoans = new DataGridView { Location = new Point(10, 10), Size = new Size(980, 580) };
            ConfigureGrid(dgvStaffLoans);

            var panelActions = new Panel
            {
                Location = new Point(1000, 10),
                Size = new Size(230, 580),
                BorderStyle = BorderStyle.FixedSingle
            };
            btnApprove = new Button { Text = "Onayla", Location = new Point(20, 30), Size = new Size(180, 32) };
            btnApprove.Click += BtnApprove_Click;
            btnDeliver = new Button { Text = "Teslim Edildi", Location = new Point(20, 80), Size = new Size(180, 32) };
            btnDeliver.Click += BtnDeliver_Click;
            btnReturn = new Button { Text = "Iade Edildi", Location = new Point(20, 130), Size = new Size(180, 32) };
            btnReturn.Click += BtnReturn_Click;
            btnRefreshStaff = new Button { Text = "Yenile", Location = new Point(20, 180), Size = new Size(180, 32) };
            btnRefreshStaff.Click += BtnRefreshStaff_Click;
            panelActions.Controls.AddRange(new Control[] { btnApprove, btnDeliver, btnReturn, btnRefreshStaff });

            var grpSummary = new GroupBox { Text = "Gunluk Ozet", Location = new Point(10, 610), Size = new Size(1220, 150) };
            lblSummaryIssued = new Label { Text = "Bugun teslim edilen kitap: 0", Location = new Point(20, 35), AutoSize = true };
            lblSummaryReturned = new Label { Text = "Bugun iade edilen kitap: 0", Location = new Point(20, 65), AutoSize = true };
            lblSummaryLate = new Label { Text = "Geciken kitap sayisi: 0", Location = new Point(20, 95), AutoSize = true };
            grpSummary.Controls.AddRange(new Control[] { lblSummaryIssued, lblSummaryReturned, lblSummaryLate });

            tabStaff.Controls.Add(dgvStaffLoans);
            tabStaff.Controls.Add(panelActions);
            tabStaff.Controls.Add(grpSummary);
        }

        private void BuildStaffProfileTab()
        {
            var grp = new GroupBox { Text = "Profil (Personel)", Location = new Point(20, 20), Size = new Size(600, 320) };
            var lblName = new Label { Text = "Ad Soyad", Location = new Point(20, 35), AutoSize = true };
            txtStaffProfileName = new TextBox { Location = new Point(160, 32), Width = 260 };
            var lblEmail = new Label { Text = "E-posta", Location = new Point(20, 75), AutoSize = true };
            txtStaffProfileEmail = new TextBox { Location = new Point(160, 72), Width = 260, ReadOnly = true };
            var lblPhone = new Label { Text = "Telefon", Location = new Point(20, 115), AutoSize = true };
            txtStaffProfilePhone = new TextBox { Location = new Point(160, 112), Width = 260 };
            var lblCurrent = new Label { Text = "Mevcut Sifre", Location = new Point(20, 155), AutoSize = true };
            txtStaffProfileCurrent = new TextBox { Location = new Point(160, 152), Width = 260, PasswordChar = '*' };
            var lblNew = new Label { Text = "Yeni Sifre", Location = new Point(20, 195), AutoSize = true };
            txtStaffProfileNew = new TextBox { Location = new Point(160, 192), Width = 260, PasswordChar = '*' };
            var lblConfirm = new Label { Text = "Yeni Sifre (Tekrar)", Location = new Point(20, 235), AutoSize = true };
            txtStaffProfileConfirm = new TextBox { Location = new Point(160, 232), Width = 260, PasswordChar = '*' };
            btnStaffProfileSave = new Button { Text = "Profili Kaydet", Location = new Point(440, 230), Size = new Size(140, 30) };
            btnStaffProfileSave.Click += BtnStaffProfileSave_Click;
            lblStaffProfileStatus = new Label { Location = new Point(20, 275), AutoSize = true, ForeColor = Color.Firebrick };
            grp.Controls.AddRange(new Control[]
            {
                lblName, txtStaffProfileName, lblEmail, txtStaffProfileEmail, lblPhone, txtStaffProfilePhone,
                lblCurrent, txtStaffProfileCurrent, lblNew, txtStaffProfileNew, lblConfirm, txtStaffProfileConfirm,
                btnStaffProfileSave, lblStaffProfileStatus
            });

            tabStaffProfile.Controls.Add(grp);
        }

        private void BuildAdminInventoryTab()
        {
            var grpInventory = new GroupBox { Text = "Envanter", Location = new Point(10, 10), Size = new Size(600, 300) };
            var lblInfo = new Label { Text = "Kitap Tanitim / Detay", Location = new Point(20, 15), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            var lblTitle = new Label { Text = "Baslik", Location = new Point(20, 40), AutoSize = true };
            txtBookTitle = new TextBox { Location = new Point(90, 37), Width = 470 };
            var lblAuthor = new Label { Text = "Yazar", Location = new Point(20, 65), AutoSize = true };
            txtBookAuthor = new TextBox { Location = new Point(90, 62), Width = 160 };
            var lblCategory = new Label { Text = "Kategori", Location = new Point(270, 65), AutoSize = true };
            txtBookCategory = new TextBox { Location = new Point(330, 62), Width = 230 };
            var lblYear = new Label { Text = "Yil", Location = new Point(20, 100), AutoSize = true };
            numBookYear = new NumericUpDown { Location = new Point(90, 97), Minimum = 1900, Maximum = 2100, Value = 2020, Width = 90 };
            var lblStock = new Label { Text = "Stok", Location = new Point(200, 100), AutoSize = true };
            numBookStock = new NumericUpDown { Location = new Point(240, 97), Maximum = 1000, Width = 90 };
            var lblShelf = new Label { Text = "Raf", Location = new Point(350, 100), AutoSize = true };
            txtBookShelf = new TextBox { Location = new Point(380, 97), Width = 180 };
            var lblSummary = new Label { Text = "Ozet", Location = new Point(20, 135), AutoSize = true };
            txtBookSummary = new TextBox { Location = new Point(90, 132), Width = 470, Height = 80, Multiline = true };
            btnAddBook = new Button { Text = "Yeni Kitap", Location = new Point(20, 230), Size = new Size(150, 30) };
            btnAddBook.Click += BtnNewBookModal_Click;
            btnUpdateBook = new Button { Text = "Guncelle", Location = new Point(190, 230), Size = new Size(150, 30) };
            btnUpdateBook.Click += BtnUpdateBook_Click;
            btnDeleteBook = new Button { Text = "Sil", Location = new Point(360, 230), Size = new Size(150, 30) };
            btnDeleteBook.Click += BtnDeleteBook_Click;
            grpInventory.Controls.AddRange(new Control[]
            {
                lblInfo, lblTitle, txtBookTitle, lblAuthor, txtBookAuthor, lblCategory, txtBookCategory,
                lblYear, numBookYear, lblStock, numBookStock, lblShelf, txtBookShelf,
                lblSummary, txtBookSummary, btnAddBook, btnUpdateBook, btnDeleteBook
            });

            dgvAdminBooks = new DataGridView { Location = new Point(10, 320), Size = new Size(1210, 440) };
            ConfigureGrid(dgvAdminBooks);
            dgvAdminBooks.SelectionChanged += DgvAdminBooks_SelectionChanged;

            tabAdminInventory.Controls.Add(grpInventory);
            tabAdminInventory.Controls.Add(dgvAdminBooks);
        }

        private void BuildAdminUsersTab()
        {
            var grpUsers = new GroupBox { Text = "Kullanici Yonetimi", Location = new Point(10, 10), Size = new Size(1230, 300) };
            var lblUserName = new Label { Text = "Ad Soyad", Location = new Point(20, 30), AutoSize = true };
            txtUserName = new TextBox { Location = new Point(100, 27), Width = 220 };
            var lblUserEmail = new Label { Text = "E-posta", Location = new Point(20, 65), AutoSize = true };
            txtUserEmail = new TextBox { Location = new Point(100, 62), Width = 220 };
            var lblUserSearch = new Label { Text = "Ogrenci/Personel Ara", Location = new Point(550, 65), AutoSize = true };
            txtUserSearch = new TextBox { Location = new Point(700, 62), Width = 200 };
            var lblUserPass = new Label { Text = "Sifre", Location = new Point(20, 100), AutoSize = true };
            txtUserPassword = new TextBox { Location = new Point(100, 97), Width = 220, PasswordChar = '*' };
            var lblUserPhone = new Label { Text = "Telefon", Location = new Point(20, 135), AutoSize = true };
            txtUserPhone = new TextBox { Location = new Point(100, 132), Width = 220 };
            var lblUserRole = new Label { Text = "Rol", Location = new Point(20, 170), AutoSize = true };
            cmbUserRole = new ComboBox { Location = new Point(100, 167), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            btnAddUser = new Button { Text = "Kullanici Ekle", Location = new Point(20, 210), Size = new Size(160, 30) };
            btnAddUser.Click += BtnAddUser_Click;
            btnUpdateRole = new Button { Text = "Guncelle", Location = new Point(190, 210), Size = new Size(160, 30) };
            btnUpdateRole.Click += BtnUpdateRole_Click;
            btnRemoveUser = new Button { Text = "Kullaniciyi Sil", Location = new Point(360, 210), Size = new Size(160, 30) };
            btnRemoveUser.Click += BtnRemoveUser_Click;
            btnNewUser = new Button { Text = "Yeni Kullanici Ekle", Location = new Point(540, 210), Size = new Size(160, 30) };
            btnNewUser.Click += (_, _) =>
            {
                OpenUserDialog();
            };
            txtUserSearch.TextChanged += (_, _) => RefreshUsers();
            grpUsers.Controls.AddRange(new Control[]
            {
                lblUserName, txtUserName, lblUserEmail, txtUserEmail, lblUserSearch, txtUserSearch, lblUserPass, txtUserPassword,
                lblUserPhone, txtUserPhone, lblUserRole, cmbUserRole,
                btnAddUser, btnUpdateRole, btnRemoveUser, btnNewUser
            });
            btnAddUser.Visible = false;

            dgvUsers = new DataGridView { Location = new Point(10, 320), Size = new Size(1230, 440) };
            ConfigureGrid(dgvUsers);
            dgvUsers.SelectionChanged += DgvUsers_SelectionChanged;

            tabAdminUsers.Controls.Add(grpUsers);
            tabAdminUsers.Controls.Add(dgvUsers);
        }

        private void BuildAdminOverviewTab()
        {
            var info = new Label { Text = "Yonetici Ozet", Location = new Point(20, 20), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            var btnGotoReports = new Button { Text = "Raporlar Sekmesine Git", Location = new Point(20, 50), Size = new Size(200, 32) };
            btnGotoReports.Click += (_, _) => tabMain.SelectedTab = tabReports;

            var grpQuick = new GroupBox { Text = "Gunluk Ozet", Location = new Point(20, 100), Size = new Size(380, 150) };
            lblQuickDaily = new Label { Text = "Gunluk Teslim: 0 | Iade: 0", Location = new Point(15, 30), AutoSize = true };
            lblQuickWeekly = new Label { Text = "Haftalik Teslim: 0 | Iade: 0", Location = new Point(15, 60), AutoSize = true };
            lblQuickMonthly = new Label { Text = "Aylik Teslim: 0 | Iade: 0", Location = new Point(15, 90), AutoSize = true };
            grpQuick.Controls.AddRange(new Control[] { lblQuickDaily, lblQuickWeekly, lblQuickMonthly });

            tabAdminOverview.Controls.Add(info);
            tabAdminOverview.Controls.Add(btnGotoReports);
            tabAdminOverview.Controls.Add(grpQuick);
        }

        private void BuildAdminProfileTab()
        {
            var grp = new GroupBox { Text = "Profil", Location = new Point(20, 20), Size = new Size(600, 300) };
            var lblName = new Label { Text = "Ad Soyad", Location = new Point(20, 35), AutoSize = true };
            txtProfileName = new TextBox { Location = new Point(140, 32), Width = 250 };
            var lblEmail = new Label { Text = "E-posta", Location = new Point(20, 75), AutoSize = true };
            txtProfileEmail = new TextBox { Location = new Point(140, 72), Width = 250, ReadOnly = true };
            var lblPhone = new Label { Text = "Telefon", Location = new Point(20, 115), AutoSize = true };
            txtProfilePhone = new TextBox { Location = new Point(140, 112), Width = 250 };
            var lblCurrent = new Label { Text = "Mevcut Sifre", Location = new Point(20, 155), AutoSize = true };
            txtProfileCurrentPass = new TextBox { Location = new Point(140, 152), Width = 250, PasswordChar = '*' };
            var lblNew = new Label { Text = "Yeni Sifre", Location = new Point(20, 195), AutoSize = true };
            txtProfileNewPass = new TextBox { Location = new Point(140, 192), Width = 250, PasswordChar = '*' };
            var lblConfirm = new Label { Text = "Yeni Sifre (Tekrar)", Location = new Point(20, 235), AutoSize = true };
            txtProfileConfirm = new TextBox { Location = new Point(140, 232), Width = 250, PasswordChar = '*' };
            btnProfileSave = new Button { Text = "Profili Kaydet", Location = new Point(420, 230), Size = new Size(140, 30) };
            btnProfileSave.Click += BtnProfileSave_Click;
            lblProfileStatus = new Label { Location = new Point(20, 270), AutoSize = true, ForeColor = Color.Firebrick };
            grp.Controls.AddRange(new Control[]
            {
                lblName, txtProfileName, lblEmail, txtProfileEmail, lblPhone, txtProfilePhone,
                lblCurrent, txtProfileCurrentPass, lblNew, txtProfileNewPass, lblConfirm, txtProfileConfirm,
                btnProfileSave, lblProfileStatus
            });

            tabAdminProfile.Controls.Add(grp);
        }

        private void BuildReportsTab()
        {
            lblReportsInfo = new Label { Text = "Gunluk/haftalik/aylik ozet ve en cok odunc alinan kitaplar", Location = new Point(20, 20), AutoSize = true };

            var grpSummary = new GroupBox { Text = "Ozet", Location = new Point(20, 50), Size = new Size(380, 130) };
            lblReportDaily = new Label { Text = "Gunluk Teslim: 0 | Iade: 0", Location = new Point(15, 25), AutoSize = true };
            lblReportWeekly = new Label { Text = "Haftalik Teslim: 0 | Iade: 0", Location = new Point(15, 55), AutoSize = true };
            lblReportMonthly = new Label { Text = "Aylik Teslim: 0 | Iade: 0", Location = new Point(15, 85), AutoSize = true };
            grpSummary.Controls.AddRange(new Control[] { lblReportDaily, lblReportWeekly, lblReportMonthly });

            var lblTopBooks = new Label { Text = "En cok odunc alinan kitaplar", Location = new Point(20, 200), AutoSize = true };
            dgvTopBooks = new DataGridView { Location = new Point(20, 225), Size = new Size(1210, 260) };
            ConfigureGrid(dgvTopBooks);

            var lblLate = new Label { Text = "Geciken odunclar", Location = new Point(20, 500), AutoSize = true };
            dgvLateLoans = new DataGridView { Location = new Point(20, 525), Size = new Size(1210, 230) };
            ConfigureGrid(dgvLateLoans);

            tabReports.Controls.Add(lblReportsInfo);
            tabReports.Controls.Add(grpSummary);
            tabReports.Controls.Add(lblTopBooks);
            tabReports.Controls.Add(dgvTopBooks);
            tabReports.Controls.Add(lblLate);
            tabReports.Controls.Add(dgvLateLoans);
        }

        private void ConfigureGrid(DataGridView grid)
        {
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.DefaultCellStyle.SelectionBackColor = Color.SteelBlue;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
        }
        private void InitializeData()
        {
            _store.Reload();
            lblCurrentUser.Text = "Giris yapilmadi";
            cmbUserRole.DataSource = Enum.GetValues(typeof(Role));
            cmbUserRole.SelectedIndex = -1;
            BindFilterCombos();
            RefreshBookList();
            RefreshStudentLoans();
            RefreshStaffLoans();
            RefreshAdminBooks();
            RefreshUsers();
            RefreshReports();
            LoadAdminProfileTabState();
            LoadStaffProfileTabState();
            LoadStudentProfileTabState();
            ResetTabsToAuthOnly();
        }

        private void LoadAdminProfileTabState()
        {
            if (_currentUser == null || _currentUser.Role != Role.Admin)
            {
                txtProfileName.Text = string.Empty;
                txtProfileEmail.Text = string.Empty;
                txtProfilePhone.Text = string.Empty;
                txtProfileCurrentPass.Text = string.Empty;
                txtProfileNewPass.Text = string.Empty;
                txtProfileConfirm.Text = string.Empty;
                lblProfileStatus.Text = string.Empty;
                return;
            }

            txtProfileName.Text = _currentUser.Name;
            txtProfileEmail.Text = _currentUser.Email;
            txtProfilePhone.Text = _currentUser.Phone;
            txtProfileCurrentPass.Text = string.Empty;
            txtProfileNewPass.Text = string.Empty;
            txtProfileConfirm.Text = string.Empty;
            lblProfileStatus.Text = string.Empty;
            lblProfileStatus.ForeColor = Color.Firebrick;
        }

        private void LoadStaffProfileTabState()
        {
            if (_currentUser == null || _currentUser.Role != Role.Staff)
            {
                txtStaffProfileName.Text = string.Empty;
                txtStaffProfileEmail.Text = string.Empty;
                txtStaffProfilePhone.Text = string.Empty;
                txtStaffProfileCurrent.Text = string.Empty;
                txtStaffProfileNew.Text = string.Empty;
                txtStaffProfileConfirm.Text = string.Empty;
                lblStaffProfileStatus.Text = string.Empty;
                return;
            }

            txtStaffProfileName.Text = _currentUser.Name;
            txtStaffProfileEmail.Text = _currentUser.Email;
            txtStaffProfilePhone.Text = _currentUser.Phone;
            txtStaffProfileCurrent.Text = string.Empty;
            txtStaffProfileNew.Text = string.Empty;
            txtStaffProfileConfirm.Text = string.Empty;
            lblStaffProfileStatus.Text = string.Empty;
            lblStaffProfileStatus.ForeColor = Color.Firebrick;
        }

        private void LoadStudentProfileTabState()
        {
            if (_currentUser == null || _currentUser.Role != Role.Student)
            {
                txtStudentProfileName.Text = string.Empty;
                txtStudentProfileEmail.Text = string.Empty;
                txtStudentProfilePhone.Text = string.Empty;
                txtStudentProfileNumber.Text = string.Empty;
                txtStudentProfileCurrent.Text = string.Empty;
                txtStudentProfileNew.Text = string.Empty;
                txtStudentProfileConfirm.Text = string.Empty;
                lblStudentProfileStatus.Text = string.Empty;
                return;
            }

            txtStudentProfileName.Text = _currentUser.Name;
            txtStudentProfileEmail.Text = _currentUser.Email;
            txtStudentProfilePhone.Text = _currentUser.Phone;
            txtStudentProfileNumber.Text = _currentUser.StudentNumber;
            txtStudentProfileCurrent.Text = string.Empty;
            txtStudentProfileNew.Text = string.Empty;
            txtStudentProfileConfirm.Text = string.Empty;
            lblStudentProfileStatus.Text = string.Empty;
            lblStudentProfileStatus.ForeColor = Color.Firebrick;
        }

        private void ResetTabsToAuthOnly()
        {
            _currentUser = null;
            lblLoginStatus.Text = string.Empty;
            txtLoginEmail.Clear();
            txtLoginPassword.Clear();
            btnLogout.Visible = false;
            ShowAuthTabOnly();
            lblCurrentUser.Text = "Giris yapilmadi";
            RefreshStudentLoans();
            RefreshStaffLoans();
            LoadAdminProfileTabState();
            LoadStaffProfileTabState();
            LoadStudentProfileTabState();
            CenterControl(grpLogin, tabAuth);
        }

        private void ShowAuthTabOnly()
        {
            tabMain.TabPages.Clear();
            tabMain.TabPages.Add(tabAuth);
            tabMain.SelectedTab = tabAuth;
            grpLogin.Visible = true;
        }

        private void ShowTabsForCurrentUser()
        {
            tabMain.TabPages.Clear();
            grpLogin.Visible = false;

            if (_currentUser == null)
            {
                btnLogout.Visible = false;
                ShowAuthTabOnly();
                CenterControl(grpLogin, tabAuth);
                return;
            }

            btnLogout.Visible = true;

            switch (_currentUser.Role)
            {
                case Role.Student:
                    tabMain.TabPages.Add(tabStudent);
                    tabMain.TabPages.Add(tabStudentProfile);
                    tabMain.SelectedTab = tabStudent;
                    break;
                case Role.Staff:
                    tabMain.TabPages.Add(tabStaff);
                    tabMain.TabPages.Add(tabStaffProfile);
                    tabMain.TabPages.Add(tabReports);
                    tabMain.SelectedTab = tabStaff;
                    break;
                case Role.Admin:
                    tabMain.TabPages.Add(tabAdminInventory);
                    tabMain.TabPages.Add(tabAdminUsers);
                    tabMain.TabPages.Add(tabAdminOverview);
                    tabMain.TabPages.Add(tabReports);
                    tabMain.TabPages.Add(tabAdminProfile);
                    tabMain.SelectedTab = tabAdminInventory;
                    break;
            }
        }

        private void BindFilterCombos()
        {
            cmbCategory.Items.Clear();
            cmbAuthor.Items.Clear();
            cmbYear.Items.Clear();

            foreach (var c in _store.DistinctCategories())
            {
                cmbCategory.Items.Add(c);
            }

            foreach (var a in _store.DistinctAuthors())
            {
                cmbAuthor.Items.Add(a);
            }

            foreach (var y in _store.DistinctYears())
            {
                cmbYear.Items.Add(y);
            }

            cmbCategory.SelectedIndex = -1;
            cmbAuthor.SelectedIndex = -1;
            cmbYear.SelectedIndex = -1;
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            lblLoginStatus.Text = string.Empty;
            var email = txtLoginEmail.Text.Trim();
            var password = txtLoginPassword.Text.Trim();

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                lblLoginStatus.Text = "E-posta ve sifre zorunludur.";
                return;
            }

            var user = _store.FindUser(email, password);
            if (user == null)
            {
                lblLoginStatus.Text = "Kullanici bulunamadi veya sifre hatali.";
                return;
            }

            _currentUser = user;
            lblCurrentUser.Text = $"{user.Name} ({user.RoleLabel})";
            ShowTabsForCurrentUser();

            RefreshStudentLoans();
            RefreshStaffLoans();
            RefreshReports();
            LoadAdminProfileTabState();
            LoadStaffProfileTabState();
            LoadStudentProfileTabState();
        }

        private void BtnLogout_Click(object? sender, EventArgs e)
        {
            ResetTabsToAuthOnly();
        }

        private void BtnRegister_Click(object? sender, EventArgs e)
        {
            var wasVisible = grpLogin.Visible;
            grpLogin.Visible = false;
            tabAuth.Refresh();

            try
            {
                using var form = new Form
                {
                    Text = "Kayit Ol",
                    Size = new Size(500, 420),
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false,
                    StartPosition = FormStartPosition.CenterScreen
                };

                var lblName = new Label { Text = "Ad Soyad", Location = new Point(18, 30), AutoSize = true };
                var txtName = new TextBox { Location = new Point(180, 26), Width = 260 };
                var lblEmail = new Label { Text = "E-posta", Location = new Point(18, 75), AutoSize = true };
                var txtEmail = new TextBox { Location = new Point(180, 71), Width = 260 };
                var lblPass = new Label { Text = "Sifre", Location = new Point(18, 120), AutoSize = true };
                var txtPass = new TextBox { Location = new Point(180, 116), Width = 260, PasswordChar = '*' };
                var lblNo = new Label { Text = "Okul numarasi", Location = new Point(18, 165), AutoSize = true };
                var txtNo = new TextBox { Location = new Point(180, 161), Width = 260 };
                var lblPhone = new Label { Text = "Telefon", Location = new Point(18, 210), AutoSize = true };
                var txtPhone = new TextBox { Location = new Point(180, 206), Width = 260 };
                var btnOk = new Button { Text = "Kayit Ol", Location = new Point(180, 260), Size = new Size(110, 32), DialogResult = DialogResult.None };
                var btnCancel = new Button { Text = "Iptal", DialogResult = DialogResult.Cancel, Location = new Point(330, 260), Size = new Size(110, 32) };
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;
                btnOk.Click += (_, _) =>
                {
                    var name = txtName.Text.Trim();
                    var email = txtEmail.Text.Trim();
                    var password = txtPass.Text.Trim();
                    var number = txtNo.Text.Trim();
                    var phone = txtPhone.Text.Trim();

                    if (string.IsNullOrWhiteSpace(name) ||
                        string.IsNullOrWhiteSpace(email) ||
                        string.IsNullOrWhiteSpace(password) ||
                        string.IsNullOrWhiteSpace(number) ||
                        string.IsNullOrWhiteSpace(phone))
                    {
                        MessageBox.Show("Tum alanlar zorunludur.");
                        return;
                    }

                    if (!IsStrongPassword(password))
                    {
                        MessageBox.Show("Parola en az 8 karakter, bir buyuk, bir kucuk harf ve rakam icermelidir.");
                        return;
                    }

                    if (_store.EmailExists(email))
                    {
                        MessageBox.Show("Bu e-posta ile kayit zaten var.");
                        return;
                    }

                    form.DialogResult = DialogResult.OK;
                };
                form.Controls.AddRange(new Control[] { lblName, txtName, lblEmail, txtEmail, lblPass, txtPass, lblNo, txtNo, lblPhone, txtPhone, btnOk, btnCancel });

                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                var user = new User
                {
                    Name = txtName.Text.Trim(),
                    Email = txtEmail.Text.Trim(),
                    Password = txtPass.Text.Trim(),
                    StudentNumber = txtNo.Text.Trim(),
                    Phone = txtPhone.Text.Trim(),
                    Role = Role.Student
                };

                _store.AddUser(user);
                MessageBox.Show("Kayit basarili. Giris yapabilirsiniz.");
                RefreshUsers();
            }
            finally
            {
                grpLogin.Visible = wasVisible;
                CenterControl(grpLogin, tabAuth);
            }
        }

        private static void CenterControl(Control control, Control parent)
        {
            if (control == null || parent == null || parent.ClientSize.Width <= 0 || parent.ClientSize.Height <= 0)
            {
                return;
            }

            control.Location = new Point(
                Math.Max(0, (parent.ClientSize.Width - control.Width) / 2),
                Math.Max(0, (parent.ClientSize.Height - control.Height) / 2));
        }

        private static bool IsStrongPassword(string password)
        {
            if (password.Length < 8)
            {
                return false;
            }

            var hasUpper = password.Any(char.IsUpper);
            var hasLower = password.Any(char.IsLower);
            var hasDigit = password.Any(char.IsDigit);
            return hasUpper && hasLower && hasDigit;
        }

        private void RefreshBookList()
        {
            var filtered = _store.FilterBooks(
                txtSearch.Text.Trim(),
                cmbCategory.Text.Trim(),
                cmbAuthor.Text.Trim(),
                cmbYear.Text.Trim());

            var items = filtered.Select(b => new
            {
                b.Id,
                Baslik = b.Title,
                Yazar = b.Author,
                Kategori = b.Category,
                Yil = b.Year,
                Stok = b.Stock,
                Raf = b.Shelf
            }).ToList();

            dgvBooks.DataSource = items;
            if (dgvBooks.Columns["Id"] != null)
            {
                dgvBooks.Columns["Id"].Visible = false;
            }
            dgvBooks.AutoResizeColumns();
        }

        private void RefreshStudentLoans()
        {
            if (_currentUser == null || _currentUser.Role != Role.Student)
            {
                dgvStudentLoans.DataSource = new List<object>();
                return;
            }

            var now = DateTime.Now;
            var items = _store.Loans
                .Where(l => l.Student.Id == _currentUser.Id)
                .Select(l => new
                {
                    Kitap = l.Book.Title,
                    Durum = l.StatusLabel(now, LibraryStore.DefaultDueDays),
                    Talep = l.RequestDate.ToShortDateString(),
                    Teslim = l.DeliveredAt?.ToShortDateString() ?? "-",
                    İade = l.ReturnedAt?.ToShortDateString() ?? "-"
                }).ToList();

            dgvStudentLoans.DataSource = items;
            dgvStudentLoans.AutoResizeColumns();
        }

        private void RefreshStaffLoans()
        {
            if (_currentUser == null || _currentUser.Role != Role.Staff)
            {
                dgvStaffLoans.DataSource = new List<object>();
                UpdateDailySummary();
                return;
            }

            var now = DateTime.Now;
            var items = _store.Loans
                .Select(l => new
                {
                    Id = l.Id,
                    Ogrenci = l.Student.Name,
                    Kitap = l.Book.Title,
                    Durum = l.StatusLabel(now, LibraryStore.DefaultDueDays),
                    Talep = l.RequestDate.ToShortDateString(),
                    Teslim = l.DeliveredAt?.ToShortDateString() ?? "-",
                    İade = l.ReturnedAt?.ToShortDateString() ?? "-"
                }).ToList();

            dgvStaffLoans.DataSource = items;
            if (dgvStaffLoans.Columns["Id"] != null)
            {
                dgvStaffLoans.Columns["Id"].Visible = false;
            }

            dgvStaffLoans.AutoResizeColumns();
            UpdateDailySummary();
        }

        private void RefreshAdminBooks()
        {
            var items = _store.Books.Select(b => new
            {
                b.Id,
                Baslik = b.Title,
                Yazar = b.Author,
                Kategori = b.Category,
                Yil = b.Year,
                Raf = b.Shelf,
                Stok = b.Stock,
                Ozet = b.Summary
            }).ToList();

            dgvAdminBooks.DataSource = items;
            if (dgvAdminBooks.Columns["Id"] != null)
            {
                dgvAdminBooks.Columns["Id"].Visible = false;
            }

            dgvAdminBooks.AutoResizeColumns();
        }

        private void RefreshUsers()
        {
            var search = txtUserSearch?.Text?.Trim() ?? string.Empty;
            var query = _store.Users.AsEnumerable();
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u =>
                    u.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    u.Phone.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    u.StudentNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    u.RoleLabel.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            var items = query.Select(u => new
            {
                u.Id,
                AdSoyad = u.Name,
                Eposta = u.Email,
                Rol = u.RoleLabel,
                Telefon = u.Phone,
                OkulNo = u.StudentNumber
            }).ToList();

            dgvUsers.DataSource = items;
            if (dgvUsers.Columns["Id"] != null)
            {
                dgvUsers.Columns["Id"].Visible = false;
            }

            dgvUsers.AutoResizeColumns();
        }

        private void RefreshReports()
        {
            var today = DateTime.Today;
            var dailyDelivered = _store.Loans.Count(l => l.DeliveredAt?.Date == today);
            var dailyReturned = _store.Loans.Count(l => l.ReturnedAt?.Date == today);

            lblReportDaily.Text = $"Gunluk Teslim: {dailyDelivered} | Iade: {dailyReturned}";

            var weekStart = today.AddDays(-7);
            var weeklyDelivered = _store.Loans.Count(l => l.DeliveredAt >= weekStart);
            var weeklyReturned = _store.Loans.Count(l => l.ReturnedAt >= weekStart);
            lblReportWeekly.Text = $"Haftalik Teslim: {weeklyDelivered} | Iade: {weeklyReturned}";

            var monthStart = new DateTime(today.Year, today.Month, 1);
            var monthlyDelivered = _store.Loans.Count(l => l.DeliveredAt >= monthStart);
            var monthlyReturned = _store.Loans.Count(l => l.ReturnedAt >= monthStart);
            lblReportMonthly.Text = $"Aylik Teslim: {monthlyDelivered} | Iade: {monthlyReturned}";

            var topBooks = _store.Books
                .OrderByDescending(b => b.BorrowedCount)
                .Take(10)
                .Select(b => new
                {
                    Baslik = b.Title,
                    Yazar = b.Author,
                    Sayi = b.BorrowedCount
                }).ToList();

            dgvTopBooks.DataSource = topBooks;
            dgvTopBooks.AutoResizeColumns();

            var now = DateTime.Now;
            var late = _store.Loans
                .Where(l => l.IsLate(now, LibraryStore.DefaultDueDays))
                .Select(l => new
                {
                    Ogrenci = l.Student.Name,
                    Kitap = l.Book.Title,
                    Talep = l.RequestDate.ToShortDateString(),
                    Teslim = l.DeliveredAt?.ToShortDateString() ?? "-",
                    GecikmeGun = l.DeliveredAt.HasValue ? (now - l.DeliveredAt.Value.AddDays(LibraryStore.DefaultDueDays)).Days : 0
                }).ToList();
            dgvLateLoans.DataSource = late;
            dgvLateLoans.AutoResizeColumns();

            lblQuickDaily.Text = lblReportDaily.Text;
            lblQuickWeekly.Text = lblReportWeekly.Text;
            lblQuickMonthly.Text = lblReportMonthly.Text;
        }

        private void UpdateDailySummary()
        {
            var today = DateTime.Today;
            var now = DateTime.Now;

            var deliveredToday = _store.Loans.Count(l => l.DeliveredAt?.Date == today);
            var returnedToday = _store.Loans.Count(l => l.ReturnedAt?.Date == today);
            var lateCount = _store.Loans.Count(l => l.IsLate(now, LibraryStore.DefaultDueDays));

            lblSummaryIssued.Text = $"Bugun teslim edilen kitap: {deliveredToday}";
            lblSummaryReturned.Text = $"Bugun iade edilen kitap: {returnedToday}";
            lblSummaryLate.Text = $"Geciken kitap sayisi: {lateCount}";
        }

        private void TxtSearch_TextChanged(object? sender, EventArgs e)
        {
            RefreshBookList();
        }

        private void FilterChanged(object? sender, EventArgs e)
        {
            RefreshBookList();
        }

        private void BtnClearFilters_Click(object? sender, EventArgs e)
        {
            txtSearch.Clear();
            cmbCategory.SelectedIndex = -1;
            cmbAuthor.SelectedIndex = -1;
            cmbYear.SelectedIndex = -1;
            RefreshBookList();
        }

        private Book? SelectedBookFromGrid()
        {
            if (dgvBooks.CurrentRow == null)
            {
                return null;
            }

            if (dgvBooks.CurrentRow.Cells["Id"]?.Value is Guid id)
            {
                return _store.Books.FirstOrDefault(b => b.Id == id);
            }

            return null;
        }

        private LoanRequest? SelectedLoanForStaff()
        {
            if (dgvStaffLoans.CurrentRow == null)
            {
                return null;
            }

            if (dgvStaffLoans.CurrentRow.Cells["Id"]?.Value is Guid id)
            {
                return _store.Loans.FirstOrDefault(l => l.Id == id);
            }

            return null;
        }

        private void DgvBooks_SelectionChanged(object? sender, EventArgs e)
        {
            var book = SelectedBookFromGrid();
            if (book == null)
            {
                lblBookTitle.Text = "Secim yok";
                lblBookSummary.Text = "-";
                lblBookStock.Text = "Stok: -";
                lblBookShelf.Text = "Raf: -";
                return;
            }

            lblBookTitle.Text = book.Title;
            lblBookSummary.Text = book.Summary;
            lblBookStock.Text = $"Stok: {book.Stock}";
            lblBookShelf.Text = $"Raf: {book.Shelf}";
        }

        private void BtnRequestLoan_Click(object? sender, EventArgs e)
        {
            if (_currentUser == null || _currentUser.Role != Role.Student)
            {
                MessageBox.Show("Odunc talebi icin ogrenci olarak giris yapin.");
                return;
            }

            var book = SelectedBookFromGrid();
            if (book == null)
            {
                MessageBox.Show("Lutfen bir kitap secin.");
                return;
            }

            if (book.Stock <= 0)
            {
                MessageBox.Show("Bu kitap su anda odunc verilemez. Stokta bulunmamaktadir.");
                return;
            }

            _store.AddLoanRequest(book.Id, _currentUser.Id);

            RefreshStudentLoans();
            RefreshStaffLoans();
            MessageBox.Show("Odunc talebiniz alindi. Durumunu takip ekranindan gorebilirsiniz.");
        }

        private void BtnStudentProfileSave_Click(object? sender, EventArgs e)
        {
            lblStudentProfileStatus.Text = string.Empty;
            if (_currentUser == null || _currentUser.Role != Role.Student)
            {
                lblStudentProfileStatus.Text = "Sadece kendi profilinizi guncelleyebilirsiniz.";
                return;
            }

            var currentPass = txtStudentProfileCurrent.Text.Trim();
            var newPass = txtStudentProfileNew.Text.Trim();
            var confirm = txtStudentProfileConfirm.Text.Trim();
            var newEmail = txtStudentProfileEmail.Text.Trim();

            if (_currentUser.Password != currentPass)
            {
                lblStudentProfileStatus.Text = "Mevcut sifre hatali.";
                return;
            }

            if (string.IsNullOrWhiteSpace(newEmail))
            {
                lblStudentProfileStatus.Text = "E-posta bos olamaz.";
                return;
            }

            if (!newEmail.Equals(_currentUser.Email, StringComparison.OrdinalIgnoreCase) && _store.EmailExists(newEmail))
            {
                lblStudentProfileStatus.Text = "Bu e-posta zaten kayitli.";
                return;
            }

            if (!string.IsNullOrWhiteSpace(newPass))
            {
                if (newPass != confirm)
                {
                    lblStudentProfileStatus.Text = "Yeni sifreler eslesmiyor.";
                    return;
                }

                if (!IsStrongPassword(newPass))
                {
                    lblStudentProfileStatus.Text = "Yeni parola en az 8 karakter, bir buyuk, bir kucuk harf ve rakam icermeli.";
                    return;
                }

                _currentUser.Password = newPass;
            }

            _currentUser.Name = txtStudentProfileName.Text.Trim();
            _currentUser.Phone = txtStudentProfilePhone.Text.Trim();
            _currentUser.Email = newEmail;

            _store.UpdateUser(_currentUser);
            _store.Reload();
            _currentUser = _store.Users.FirstOrDefault(u => u.Id == _currentUser.Id);
            lblCurrentUser.Text = $"{_currentUser?.Name} ({_currentUser?.RoleLabel})";
            LoadStudentProfileTabState();
            lblStudentProfileStatus.ForeColor = Color.ForestGreen;
            lblStudentProfileStatus.Text = "Profil guncellendi.";
        }

        private void BtnApprove_Click(object? sender, EventArgs e)
        {
            var loan = SelectedLoanForStaff();
            if (loan == null)
            {
                MessageBox.Show("Lutfen bir talep secin.");
                return;
            }

            var result = _store.ApproveLoan(loan.Id);
            if (!result.ok)
            {
                MessageBox.Show(result.message);
                return;
            }

            RefreshStaffLoans();
            RefreshStudentLoans();
        }

        private void BtnDeliver_Click(object? sender, EventArgs e)
        {
            var loan = SelectedLoanForStaff();
            if (loan == null)
            {
                MessageBox.Show("Lutfen bir talep secin.");
                return;
            }

            var result = _store.DeliverLoan(loan.Id);
            if (!result.ok)
            {
                MessageBox.Show(result.message);
                return;
            }

            RefreshStaffLoans();
            RefreshStudentLoans();
            RefreshBookList();
            RefreshAdminBooks();
            RefreshReports();
        }

        private void BtnReturn_Click(object? sender, EventArgs e)
        {
            var loan = SelectedLoanForStaff();
            if (loan == null)
            {
                MessageBox.Show("Lutfen bir talep secin.");
                return;
            }

            var result = _store.ReturnLoan(loan.Id);
            if (!result.ok)
            {
                MessageBox.Show(result.message);
                return;
            }

            RefreshStaffLoans();
            RefreshStudentLoans();
            RefreshBookList();
            RefreshAdminBooks();
            RefreshReports();
        }

        private void BtnRefreshStaff_Click(object? sender, EventArgs e)
        {
            RefreshStaffLoans();
        }

        private void BtnStaffProfileSave_Click(object? sender, EventArgs e)
        {
            lblStaffProfileStatus.Text = string.Empty;
            if (_currentUser == null || _currentUser.Role != Role.Staff)
            {
                lblStaffProfileStatus.Text = "Sadece kendi profilinizi guncelleyebilirsiniz.";
                return;
            }

            var currentPass = txtStaffProfileCurrent.Text.Trim();
            var newPass = txtStaffProfileNew.Text.Trim();
            var confirm = txtStaffProfileConfirm.Text.Trim();

            if (_currentUser.Password != currentPass)
            {
                lblStaffProfileStatus.Text = "Mevcut sifre hatali.";
                return;
            }

            if (!string.IsNullOrWhiteSpace(newPass))
            {
                if (newPass != confirm)
                {
                    lblStaffProfileStatus.Text = "Yeni sifreler eslesmiyor.";
                    return;
                }

                if (!IsStrongPassword(newPass))
                {
                    lblStaffProfileStatus.Text = "Yeni parola en az 8 karakter, bir buyuk, bir kucuk harf ve rakam icermeli.";
                    return;
                }

                _currentUser.Password = newPass;
            }

            _currentUser.Name = txtStaffProfileName.Text.Trim();
            _currentUser.Phone = txtStaffProfilePhone.Text.Trim();

            _store.UpdateUser(_currentUser);
            _store.Reload();
            _currentUser = _store.Users.FirstOrDefault(u => u.Id == _currentUser.Id);
            lblCurrentUser.Text = $"{_currentUser?.Name} ({_currentUser?.RoleLabel})";
            LoadStaffProfileTabState();
            lblStaffProfileStatus.ForeColor = Color.ForestGreen;
            lblStaffProfileStatus.Text = "Profil guncellendi.";
        }

        private void BtnAddBook_Click(object? sender, EventArgs e)
        {
            // no-op: replaced by modal
        }

        private void ClearBookForm()
        {
            txtBookTitle.Clear();
            txtBookAuthor.Clear();
            txtBookCategory.Clear();
            txtBookShelf.Clear();
            txtBookSummary.Clear();
            numBookYear.Value = numBookYear.Minimum;
            numBookStock.Value = 0;
            dgvAdminBooks.ClearSelection();
        }

        private void GridRowHoverOn(object? sender, DataGridViewCellEventArgs e)
        {
            if (sender is not DataGridView grid) return;
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var row = grid.Rows[e.RowIndex];
            row.DefaultCellStyle.BackColor = Color.AliceBlue;
        }

        private void GridRowHoverOff(object? sender, DataGridViewCellEventArgs e)
        {
            if (sender is not DataGridView grid) return;
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var row = grid.Rows[e.RowIndex];
            if (!row.Selected)
            {
                row.DefaultCellStyle.BackColor = Color.White;
            }
        }

        private void BtnNewBookModal_Click(object? sender, EventArgs e)
        {
            using var form = new Form
            {
                Text = "Yeni Kitap",
                Size = new Size(440, 400),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent
            };

            var lblTitle = new Label { Text = "Baslik", Location = new Point(20, 25), AutoSize = true };
            var txtTitle = new TextBox { Location = new Point(120, 22), Width = 260 };
            var lblAuthor = new Label { Text = "Yazar", Location = new Point(20, 65), AutoSize = true };
            var txtAuthor = new TextBox { Location = new Point(120, 62), Width = 260 };
            var lblCategory = new Label { Text = "Kategori", Location = new Point(20, 105), AutoSize = true };
            var txtCategory = new TextBox { Location = new Point(120, 102), Width = 260 };
            var lblYear = new Label { Text = "Yil", Location = new Point(20, 145), AutoSize = true };
            var numYear = new NumericUpDown { Location = new Point(120, 142), Minimum = 1900, Maximum = 2100, Value = 2020, Width = 100 };
            var lblStock = new Label { Text = "Stok", Location = new Point(240, 145), AutoSize = true };
            var numStock = new NumericUpDown { Location = new Point(280, 142), Maximum = 1000, Width = 100 };
            var lblShelf = new Label { Text = "Raf", Location = new Point(20, 185), AutoSize = true };
            var txtShelf = new TextBox { Location = new Point(120, 182), Width = 260 };
            var lblSummary = new Label { Text = "Ozet", Location = new Point(20, 225), AutoSize = true };
            var txtSummary = new TextBox { Location = new Point(120, 222), Width = 260, Height = 80, Multiline = true };

            var btnOk = new Button { Text = "Kaydet", Location = new Point(120, 320), Size = new Size(90, 30) };
            var btnCancel = new Button { Text = "Iptal", Location = new Point(230, 320), Size = new Size(90, 30), DialogResult = DialogResult.Cancel };
            btnOk.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(txtTitle.Text) ||
                    string.IsNullOrWhiteSpace(txtAuthor.Text) ||
                    string.IsNullOrWhiteSpace(txtCategory.Text) ||
                    string.IsNullOrWhiteSpace(txtShelf.Text))
                {
                    MessageBox.Show("Kitap eklemek icin tum alanlar zorunludur.");
                    return;
                }

                var book = new Book
                {
                    Title = txtTitle.Text.Trim(),
                    Author = txtAuthor.Text.Trim(),
                    Category = txtCategory.Text.Trim(),
                    Shelf = txtShelf.Text.Trim(),
                    Summary = txtSummary.Text.Trim(),
                    Year = (int)numYear.Value,
                    Stock = (int)numStock.Value
                };

                _store.AddBook(book);
                form.DialogResult = DialogResult.OK;
            };

            form.Controls.AddRange(new Control[]
            {
                lblTitle, txtTitle, lblAuthor, txtAuthor, lblCategory, txtCategory,
                lblYear, numYear, lblStock, numStock, lblShelf, txtShelf,
                lblSummary, txtSummary, btnOk, btnCancel
            });

            form.AcceptButton = btnOk;
            form.CancelButton = btnCancel;

            if (form.ShowDialog(this) == DialogResult.OK)
            {
                BindFilterCombos();
                RefreshBookList();
                RefreshAdminBooks();
                RefreshReports();
            }
        }

        private void BtnUpdateBook_Click(object? sender, EventArgs e)
        {
            if (dgvAdminBooks.CurrentRow == null)
            {
                MessageBox.Show("Lutfen duzenlemek icin bir kitap secin.");
                return;
            }

            if (dgvAdminBooks.CurrentRow.Cells["Id"]?.Value is not Guid id)
            {
                MessageBox.Show("Secilen kitap okunamadi.");
                return;
            }

            var book = _store.Books.FirstOrDefault(b => b.Id == id);
            if (book == null)
            {
                MessageBox.Show("Kitap bulunamadi.");
                return;
            }

            book.Title = txtBookTitle.Text.Trim();
            book.Author = txtBookAuthor.Text.Trim();
            book.Category = txtBookCategory.Text.Trim();
            book.Shelf = txtBookShelf.Text.Trim();
            book.Summary = txtBookSummary.Text.Trim();
            book.Year = (int)numBookYear.Value;
            book.Stock = (int)numBookStock.Value;

            _store.UpdateBook(book);
            BindFilterCombos();
            RefreshBookList();
            RefreshAdminBooks();
        }

        private void BtnDeleteBook_Click(object? sender, EventArgs e)
        {
            if (dgvAdminBooks.CurrentRow == null)
            {
                MessageBox.Show("Lutfen silmek icin bir kitap secin.");
                return;
            }

            if (dgvAdminBooks.CurrentRow.Cells["Id"]?.Value is not Guid id)
            {
                MessageBox.Show("Secilen kitap okunamadi.");
                return;
            }

            var book = _store.Books.FirstOrDefault(b => b.Id == id);
            if (book == null)
            {
                MessageBox.Show("Kitap bulunamadi.");
                return;
            }

            if (MessageBox.Show("Kitap silinsin mi?", "Onay", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                _store.RemoveBook(book.Id);
                BindFilterCombos();
                RefreshBookList();
                RefreshAdminBooks();
            }
        }

        private void DgvAdminBooks_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvAdminBooks.CurrentRow == null)
            {
                return;
            }

            if (dgvAdminBooks.CurrentRow.Cells["Id"]?.Value is not Guid id)
            {
                return;
            }

            var book = _store.Books.FirstOrDefault(b => b.Id == id);
            if (book == null)
            {
                return;
            }

            txtBookTitle.Text = book.Title;
            txtBookAuthor.Text = book.Author;
            txtBookCategory.Text = book.Category;
            txtBookShelf.Text = book.Shelf;
            txtBookSummary.Text = book.Summary;
            numBookYear.Value = Math.Max(numBookYear.Minimum, Math.Min(numBookYear.Maximum, book.Year));
            numBookStock.Value = Math.Max(numBookStock.Minimum, Math.Min(numBookStock.Maximum, book.Stock));
            dgvAdminBooks.ClearSelection();
        }

        private void BtnAddUser_Click(object? sender, EventArgs e)
        {
            OpenUserDialog();
        }

        private void BtnUpdateRole_Click(object? sender, EventArgs e)
        {
            if (dgvUsers.CurrentRow == null)
            {
                MessageBox.Show("Lutfen bir kullanici secin.");
                return;
            }

            if (dgvUsers.CurrentRow.Cells["Id"]?.Value is not Guid id)
            {
                MessageBox.Show("Kullanici okunamadi.");
                return;
            }

            var user = _store.Users.FirstOrDefault(u => u.Id == id);
            if (user == null)
            {
                MessageBox.Show("Kullanici bulunamadi.");
                return;
            }

            if (cmbUserRole.SelectedItem is Role role)
            {
                user.Role = role;
            }

            user.Name = txtUserName.Text.Trim();
            user.Email = txtUserEmail.Text.Trim();
            user.Phone = txtUserPhone.Text.Trim();

            if (!string.IsNullOrWhiteSpace(txtUserPassword.Text))
            {
                if (!IsStrongPassword(txtUserPassword.Text))
                {
                    MessageBox.Show("Parola en az 8 karakter, bir buyuk, bir kucuk harf ve rakam icermelidir.");
                    return;
                }

                user.Password = txtUserPassword.Text.Trim();
            }

            _store.UpdateUser(user);
            RefreshUsers();
        }

        private void BtnRemoveUser_Click(object? sender, EventArgs e)
        {
            if (dgvUsers.CurrentRow == null)
            {
                MessageBox.Show("Lutfen silmek icin bir kullanici secin.");
                return;
            }

            if (dgvUsers.CurrentRow.Cells["Id"]?.Value is not Guid id)
            {
                MessageBox.Show("Kullanici okunamadi.");
                return;
            }

            var user = _store.Users.FirstOrDefault(u => u.Id == id);
            if (user == null)
            {
                MessageBox.Show("Kullanici bulunamadi.");
                return;
            }

            if (user.Role == Role.Admin)
            {
                MessageBox.Show("Yonetici hesabi silinemez.");
                return;
            }

            if (MessageBox.Show("Kullanici silinsin mi?", "Onay", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                _store.RemoveUser(user.Id);
                RefreshUsers();
            }
        }

        private void DgvUsers_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvUsers.CurrentRow == null)
            {
                return;
            }

            if (dgvUsers.CurrentRow.Cells["Id"]?.Value is not Guid id)
            {
                return;
            }

            var user = _store.Users.FirstOrDefault(u => u.Id == id);
            if (user == null)
            {
                return;
            }

            txtUserName.Text = user.Name;
            txtUserEmail.Text = user.Email;
            txtUserPhone.Text = user.Phone;
            cmbUserRole.SelectedItem = user.Role;
        }

        private void ClearUserForm()
        {
            txtUserName.Clear();
            txtUserEmail.Clear();
            txtUserPassword.Clear();
            txtUserPhone.Clear();
            cmbUserRole.SelectedIndex = -1;
            dgvUsers.ClearSelection();
        }

        private void OpenUserDialog()
        {
            using var form = new Form
            {
                Text = "Yeni Kullanici",
                Size = new Size(420, 360),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent
            };

            var lblName = new Label { Text = "Ad Soyad", Location = new Point(20, 25), AutoSize = true };
            var txtName = new TextBox { Location = new Point(160, 22), Width = 220 };
            var lblEmail = new Label { Text = "E-posta", Location = new Point(20, 65), AutoSize = true };
            var txtEmail = new TextBox { Location = new Point(160, 62), Width = 220 };
            var lblPass = new Label { Text = "Sifre", Location = new Point(20, 105), AutoSize = true };
            var txtPass = new TextBox { Location = new Point(160, 102), Width = 220, PasswordChar = '*' };
            var lblPhone = new Label { Text = "Telefon", Location = new Point(20, 145), AutoSize = true };
            var txtPhone = new TextBox { Location = new Point(160, 142), Width = 220 };
            var lblRole = new Label { Text = "Rol", Location = new Point(20, 185), AutoSize = true };
            var cmbRole = new ComboBox { Location = new Point(160, 182), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbRole.DataSource = Enum.GetValues(typeof(Role));
            if (cmbRole.Items.Count > 0)
            {
                cmbRole.SelectedItem = Role.Student;
            }
            var lblNumber = new Label { Text = "Okul No (ogrenci)", Location = new Point(20, 225), AutoSize = true };
            var txtNumber = new TextBox { Location = new Point(160, 222), Width = 220 };

            var btnOk = new Button { Text = "Kaydet", Location = new Point(160, 270), Size = new Size(90, 30) };
            var btnCancel = new Button { Text = "Iptal", Location = new Point(290, 270), Size = new Size(90, 30), DialogResult = DialogResult.Cancel };
            btnOk.Click += (_, _) =>
            {
                var name = txtName.Text.Trim();
                var email = txtEmail.Text.Trim();
                var pass = txtPass.Text.Trim();
                var phone = txtPhone.Text.Trim();
                var number = txtNumber.Text.Trim();
                if (string.IsNullOrWhiteSpace(name) ||
                    string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(pass) ||
                string.IsNullOrWhiteSpace(phone) ||
                cmbRole.SelectedIndex < 0)
                {
                    MessageBox.Show("Tum alanlar zorunludur.");
                    return;
                }

                if (!IsStrongPassword(pass))
                {
                    MessageBox.Show("Parola en az 8 karakter, bir buyuk, bir kucuk harf ve rakam icermelidir.");
                    return;
                }

                if (_store.EmailExists(email))
                {
                    MessageBox.Show("Bu e-posta zaten kayitli.");
                    return;
                }

                var role = (Role)cmbRole.SelectedItem!;
                var user = new User
                {
                    Name = name,
                    Email = email,
                    Password = pass,
                    Phone = phone,
                    Role = role,
                    StudentNumber = role == Role.Student ? number : string.Empty
                };

                _store.AddUser(user);
                form.DialogResult = DialogResult.OK;
            };

            form.Controls.AddRange(new Control[]
            {
                lblName, txtName, lblEmail, txtEmail, lblPass, txtPass, lblPhone, txtPhone,
                lblRole, cmbRole, lblNumber, txtNumber, btnOk, btnCancel
            });

            form.AcceptButton = btnOk;
            form.CancelButton = btnCancel;

            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshUsers();
            }
        }

        private void BtnProfileSave_Click(object? sender, EventArgs e)
        {
            lblProfileStatus.Text = string.Empty;
            if (_currentUser == null || _currentUser.Role != Role.Admin)
            {
                lblProfileStatus.Text = "Sadece yonetici kendi profilini guncelleyebilir.";
                return;
            }

            var currentPass = txtProfileCurrentPass.Text.Trim();
            var newPass = txtProfileNewPass.Text.Trim();
            var confirm = txtProfileConfirm.Text.Trim();

            if (_currentUser.Password != currentPass)
            {
                lblProfileStatus.Text = "Mevcut sifre hatali.";
                return;
            }

            if (!string.IsNullOrWhiteSpace(newPass))
            {
                if (newPass != confirm)
                {
                    lblProfileStatus.Text = "Yeni sifreler eslesmiyor.";
                    return;
                }

                if (!IsStrongPassword(newPass))
                {
                    lblProfileStatus.Text = "Yeni parola en az 8 karakter, bir buyuk, bir kucuk harf ve rakam icermeli.";
                    return;
                }

                _currentUser.Password = newPass;
            }

            _currentUser.Name = txtProfileName.Text.Trim();
            _currentUser.Phone = txtProfilePhone.Text.Trim();

            _store.UpdateUser(_currentUser);
            _store.Reload();
            _currentUser = _store.Users.FirstOrDefault(u => u.Id == _currentUser.Id);
            lblCurrentUser.Text = $"{_currentUser?.Name} ({_currentUser?.RoleLabel})";
            LoadAdminProfileTabState();
            lblProfileStatus.ForeColor = Color.ForestGreen;
            lblProfileStatus.Text = "Profil guncellendi.";
        }
    }
}
