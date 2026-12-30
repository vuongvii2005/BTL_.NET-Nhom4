using MocCafe.Models;
using MocCafe.Repositories;
using MocCafe.Services;
using MocCafe.ViewModels.Dashboard;
using MySqlConnector;

static void Check(bool condition, string label)
{
    if (!condition) throw new Exception("Failed: " + label);
    Console.WriteLine("OK  " + label);
}

static void Reject(Action action, string label)
{
    try { action(); }
    catch (InvalidOperationException) { Check(true, label); return; }
    throw new Exception("Expected rejection: " + label);
}

// Bình thường test chạy trên SQLite trong RAM. Chỉ dùng MySQL khi có MOCCAFE_TEST_DB.
static CafeDatabase Open()
{
    if (Environment.GetEnvironmentVariable("MOCCAFE_TEST_DB") is not string connection)
        return new CafeDatabase();
    var config = new MySqlConnectionStringBuilder(connection);
    if (!config.Database.StartsWith("moccafe_test_", StringComparison.Ordinal))
        throw new Exception("Only use an empty moccafe_test_* schema.");
    return new CafeDatabase(connection);
}

var cashTest = new Thread(() =>
{
    var input = new MocCafe.Views.MoneyInput();
    foreach (char digit in "1250000")
    {
        input.CaretIndex = input.Text.Length;
        input.SelectedText = digit.ToString();
    }
    Check(input.Text == "1.250.000" && input.Value == 1250000, "shift cash grouping");
    input.Select(2, 1);
    input.SelectedText = "5";
    Check(input.Value == 1550000, "edit grouped cash");
    input.Text = "100000";
    Check(input.Text == "100.000" && input.Value - 80000 == 20000, "quick cash amount and change");
    input.Text = "999.999.999.999";
    Check(input.Value == 999999999999m, "maximum shift cash");
    input.Text = "1000000000000";
    Reject(() => _ = input.Value, "cash exceeds limit");
    input.Clear();
    Reject(() => _ = input.Value, "empty shift cash");
});
cashTest.SetApartmentState(ApartmentState.STA);
cashTest.Start();
cashTest.Join();

using var database = Open();
var accounts = new AccountService(database);
var secret = Guid.NewGuid().ToString();
Reject(() => accounts.CreateManager("Quản lý", "owner", "123"), "short password");
accounts.CreateManager("Quản lý", "owner", secret);
Reject(() => accounts.CreateManager("Quản lý", "owner2", secret), "single bootstrap");
Reject(() => accounts.SignIn("owner", "wrong"), "reject bad password");
var owner = accounts.SignIn("owner", secret);
owner.SaveEmployee(0, "Pha chế", "bar", Role.PhaChe, false, secret);
owner.SaveEmployee(0, "Thu ngân", "cashier", Role.NhanVien, false, secret);
var kitchen = accounts.SignIn("bar", secret);
var cashier = accounts.SignIn("cashier", secret);
var cashierScreen = new MainViewModel(cashier);
Check(cashierScreen.NeedsOpeningShift, "prompt cashier on login");
Check(!cashierScreen.Cashier.CanPay && cashierScreen.Cashier.OrderHint.Contains("Mở ca"), "closed shift hint");
Check(!new MainViewModel(kitchen).NeedsOpeningShift, "skip kitchen shift prompt");
var admin = new CatalogRepository(owner);
var sales = new SalesRepository(cashier);
var bar = new SalesRepository(kitchen);
var customers = new CustomerRepository(owner);
Reject(() => kitchen.OpenShift(100), "bar cannot sell");
Reject(() => cashier.Employees(), "cashier cannot see employees");
Reject(() => bar.Sales(DateTime.Today, DateTime.Today), "bar cannot read bills");
Reject(() => new CatalogRepository(cashier).SaveIngredient(new(0, "X", "g", 0, 0, null, false)), "stock permissions");
var menu = admin.GetCatalog();
foreach (var i in menu.Ingredients) admin.SaveIngredient(i with { Cost = 10 });
menu = admin.GetCatalog();
var coffee = menu.Products.Single(p => p.Id == 1);
admin.SaveIngredient(new(0, "Đào", "g", 0, 10, null, false));
var peach = admin.GetCatalog().Ingredients.Single(i => i.Name == "Đào");
admin.SaveTopping(new Topping(0, "Đào tươi", 6000, peach.Id, 35, true));
admin.SaveProduct(new Product(0, "Trà đào", "Trà", 30000, 39000, true, [new Portion(2, 150, 180), new Portion(peach.Id, 35, 40)]));
var tea = admin.GetCatalog().Products.Single(p => p.Name == "Trà đào");
Check(tea.LargePrice == 39000 && tea.Recipe.Count == 2, "create product with custom recipe");
admin.SaveProduct(tea with { Active = false });
Check(!admin.GetCatalog().Products.Single(p => p.Id == tea.Id).Active, "hide product");
var inventory = new InventoryService(menu);
var line = new OrderLine(coffee, false, 100, "Ít đá", null, 2, "Tách đá");
Check(inventory.Available(line, new Dictionary<int, int>()) == 25, "25 cups");
var mix = line with { Large = true, Sugar = 50, Topping = menu.Toppings.Single() };
var amounts = inventory.CalculateRequirements([mix]);
Check(amounts[3] == 76 && amounts[4] == 30 && amounts[5] == 60 && amounts[7] == 2, "recipe per cup, sugar, topping");
Check(mix.Amount == 70000 && inventory.Cost(mix) == 1090, "cost and total");
Reject(() => sales.Send(1, [line]), "shift required");
cashier.OpenShift(500000);
cashierScreen = new MainViewModel(cashier);
Check(!cashierScreen.NeedsOpeningShift, "resume open shift without prompt");
cashierScreen.Cashier.Select(1);
Check(!cashierScreen.Cashier.CanSplit && cashierScreen.Cashier.OrderHint.Contains("Chọn đồ uống"), "empty table hint");
Check(new MainViewModel(owner).NeedsOpeningShift, "another cashier's shift does not suppress manager prompt");
Reject(() => cashier.OpenShift(0), "one open shift");
int shiftId = cashier.Shifts().Single().Id;
var cashBill = new Checkout(0, [line], [], null, null, 0, PaymentMethod.Cash, 100000, 50000);
Reject(() => sales.Pay(cashBill with { Received = 30000 }), "underpayment");
Reject(() => sales.Send(1, [line with { Quantity = 26 }]), "insufficient inventory");
Check(admin.Movements(1).Count == 0 && sales.Pending().Count == 0, "rollback after failed payment");
sales.Send(1, [line]);
cashierScreen.Reload.Execute(null);
Check(cashierScreen.Cashier.CanSplit && !cashierScreen.Cashier.CanSend &&
    cashierScreen.Cashier.OrderHint.Contains("Thêm món"), "served table allows splitting and explains sending");
sales.Send(2, [mix]);
var kitchenScreen = new MainViewModel(kitchen);
Check(kitchenScreen.Waiting.Count() == 2 && !kitchenScreen.Making.Any() && !kitchenScreen.Ready.Any(), "kitchen waiting lane");
var ticket = bar.Pending().First();
Reject(() => sales.Advance(ticket), "cashier cannot advance orders");
bar.Advance(ticket);
kitchenScreen.RefreshQueue();
Check(kitchenScreen.Making.Single().Id == ticket.Id && kitchenScreen.Waiting.Count() == 1, "kitchen making lane");
Reject(() => bar.Advance(ticket), "stale status");
bar.Advance(bar.Pending().First());
kitchenScreen.RefreshQueue();
Check(kitchenScreen.Ready.Single().Id == ticket.Id, "kitchen ready lane");
bar.Advance(bar.Pending().First());
Check(bar.Pending().Count == 1 && sales.OpenLines().Count == 2, "delivery and payment are independent");
var first = sales.OpenLines().Single(x => x.TableId == 1).Line;
sales.Move(1, 2, [first]);
Check(sales.OpenLines().All(x => x.TableId == 2), "merge tables");
var split = new Checkout(2, [], [first with { Quantity = 1 }], null, null, 0, PaymentMethod.Cash, 100000, 25000);
sales.Pay(split);
// Thử thu lại phần vừa tách để kiểm tra có bị tính tiền hai lần không.
Reject(() => sales.Pay(split), "same request only once");
Reject(() => sales.Pay(new Checkout(2, [], split.Served, null, null, 0, PaymentMethod.Cash, 100000, 25000)),
    "reject stale split from second cashier");
var rest = sales.OpenLines().Select(x => x.Line).ToArray();
Check(rest.Sum(x => x.Quantity) == 3, "split by cup");
var cashierMembers = new CustomerRepository(cashier);
cashierMembers.SaveCustomer(0, "Linh", "0901234567");
Reject(() => new CustomerRepository(kitchen).SaveCustomer(0, "Hà", "0901234568"), "bar cannot add customers");
cashierScreen.Reload.Execute(null);
var counter = cashierScreen.Cashier;
counter.Select(2);
counter.CustomerPhone = "0901234567";
Check(counter.SelectedCustomer?.Name == "Linh", "look up customer by phone");
counter.Select(0);
Check(counter.SelectedCustomer == null, "table customer not carried to takeaway");
counter.Select(2);
Check(counter.SelectedCustomer?.Phone == "0901234567", "return to table customer");
counter.ChangeCustomer.Execute(null);
Check(counter.CustomerPhone == "" && counter.SelectedCustomer == null, "clear customer selection");
counter.CustomerPhone = "0901234567";
customers.SavePromotion(new(0, "MOC10", 10, 30000, DateTime.Today, DateTime.Today, true));
var promo = customers.Promotions().Single();
Reject(() => Payment.Quote(20000, promo, null, 0), "promo minimum");
Reject(() => Payment.Quote(50000, promo with { To = DateTime.Today.AddDays(-1) }, null, 0), "promo expiry");
var member = customers.Customers().Single();
Reject(() => cashierMembers.SaveCustomer(member.Id, "Đổi tên", member.Phone), "cashier cannot edit customers");
var transfer = new Checkout(2, [], rest, member, promo, 0, PaymentMethod.Transfer, 85500, 85500);
sales.Pay(transfer);
cashierScreen.Reload.Execute(null);
Check(counter.SelectedCustomer == null, "clear customer when table paid elsewhere");
Reject(() => sales.Pay(transfer), "double collection");
Check(sales.OpenLines().Count == 0 && admin.Movements(1).Count == 2, "no duplicate deductions");
member = customers.Customers().Single();
Check(member.Points == 8, "member points earned after discount");
Reject(() => sales.Pay(cashBill with { Customer = member, Points = 9 }), "points overdraft");
sales.Pay(cashBill with { Customer = member, Points = 5, ExpectedTotal = 45000 });
Check(customers.Customers().Single().Points == 7, "deduct and earn points");
var bills = sales.Sales(DateTime.Today, DateTime.Today);
Check(bills.Count == 3 && bills.First().Change == 55000 && bills.First().Details.Contains("Tách đá"), "receipt history");
cashierScreen.Reload.Execute(null);
var history = cashierScreen.Report;
history.Search = $"#{bills[0].Id:000}";
Check(history.MatchCount == 1 && history.History.Single().Id == bills[0].Id, "find receipt by number");
history.Search = "linh";
Check(history.MatchCount == 2, "find receipts by customer");
history.Search = "";
Check(history.MatchCount == 3, "restore current shift history");
var report = new SalesReport(new SalesRepository(owner).Sales(DateTime.Today, DateTime.Today, shiftId));
Check(report.Revenue == 155500 && report.Cash == 70000 && report.Transfer == 85500 &&
    report.Cups == 6 && report.Profit == 150480, "report reconciliation");
Check(report.RevenueBars(DateTime.Today, DateTime.Today).Sum(b => b.Value) == report.Revenue &&
    report.ByCashier.Single().Value == report.Revenue, "chart totals");
Check(new SalesRepository(owner).Sales(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1)).Count == 0, "date filter");
var shift = cashier.Shifts().Single();
Check(shift.Expected == 570000, "expected cash excludes transfers and change");
cashier.CloseShift(shift.Id, 569000, "Bàn giao");
Check(new MainViewModel(cashier).NeedsOpeningShift, "prompt again after closing shift");
Check(owner.Shifts().Single(s => s.Id == shiftId).Difference == -1000, "cash discrepancy");
Check(cashier.Shifts().Count == 0 && sales.Sales(DateTime.Today, DateTime.Today, shiftId).Count == 0,
    "closed shift hidden from cashier even by id");
Reject(() => sales.Pay(cashBill), "no sale after close");
admin.SaveSupplier(new Supplier(0, "Nguồn", "0901234567", true));
admin.AdjustStock(1, MovementType.Receive, 370, 20, admin.Suppliers().Single().Id, "", 370);
Check(admin.Movements(1).First().Supplier == "Nguồn", "supplier ledger");
Reject(() => admin.AdjustStock(1, MovementType.Waste, 1, 0, null, "", 370), "stale inventory");
admin.AdjustStock(1, MovementType.Count, 735, 0, null, "", 740);
admin.AdjustStock(1, MovementType.Waste, 5, 0, null, "", 735);
var bean = admin.GetCatalog().Ingredients.Single(i => i.Id == 1);
Check(bean.Stock == 730 && bean.Cost == 15, "weighted cost and stock ledger");
admin.SaveProduct(coffee with { Price = 30000 });
Check(new SalesRepository(owner).Sales(DateTime.Today, DateTime.Today, shiftId).First().Total == 45000, "preserve previous prices");
cashier.OpenShift(0);
Check(cashier.Shifts().Single().Id != shiftId && sales.Sales(DateTime.Today, DateTime.Today).Count == 0,
    "new shift cannot see prior receipts");
cashier.CloseShift(cashier.Shifts().Single().Id, 0, "");
owner.SaveEmployee(cashier.User.Id, "Thu ngân", "cashier", Role.NhanVien, true, "");
Reject(() => cashier.OpenShift(0), "session revoked");
var qr = VietQr.Payload("970436", "123456789", 50000);
Check(qr.Contains("QRIBFTTA53037045405500005802VN6304"), "QR amount and account transfer");
Check(VietQr.Image("970436", "123456789", 50000).Length > 500, "local QR image");
