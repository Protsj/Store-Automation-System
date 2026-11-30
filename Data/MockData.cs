namespace StoreAutomatization.Data;

using StoreAutomatization.Models;
using StoreAutomatization.Repositories;

/// <summary>
/// Seeds initial Ukrainian retail catalog, customers, shops, and sample paid receipts into an empty database.
/// </summary>
public class MockData
{
    /// <summary>
    /// Populates customers, shops, categories, products with nutritional metadata, and receipt history.
    /// </summary>
    public static void Initialize(IStoreRepository repository)
    {
        if (repository.GetAllProducts().Count > 0 || repository.GetAllCategories().Count > 0)
            throw new InvalidOperationException("База даних вже містить товари або категорії. Тестові дані завантажуються лише в порожній каталог.");

        /////////////////////////////////////////////////////////////////////////////////
        // 1. SEED CUSTOMERS
        /////////////////////////////////////////////////////////////////////////////////
        var customers = new[]
        {
            new Customer { name = "Олександр Петренко", phone = "+380501112233" },
            new Customer { name = "Ірина Ковальчук", phone = "+380672223344" },
            new Customer { name = "Дмитро Мельник", phone = "+380933334455" },
            new Customer { name = "Ольга Бойко", phone = "+380504445566" },
            new Customer { name = "Максим Шевченко", phone = "+380675556677" },
            new Customer { name = "Анна Ткаченко", phone = "+380936667788" },
            new Customer { name = "Віктор Романенко", phone = "+380507778899" },
            new Customer { name = "Іван", phone = "+380678889900" }
        };
        foreach (var c in customers) 
            repository.AddCustomer(c);

        /////////////////////////////////////////////////////////////////////////////////
        // 2. SEED SHOPS
        /////////////////////////////////////////////////////////////////////////////////
        var shops = new[]
        {
            new Shop { name = "Сільпо", address = "просп. Берестейський, 24" },
            new Shop { name = "АТБ", address = "вул. Хрещатик, 10" },
            new Shop { name = "Novus", address = "вул. Велика Васильківська, 55" },
            new Shop { name = "Ашан", address = "вул. Антоновича, 176" },
            new Shop { name = "МегаМаркет", address = "вул. Вадима Гетьмана, 6" }
        };
        foreach (var s in shops) 
            repository.AddShop(s);

        /////////////////////////////////////////////////////////////////////////////////
        // 3. SEED CATEGORIES
        /////////////////////////////////////////////////////////////////////////////////
        var categoryNames = new[]
        {
            "Фрукти та ягоди", "Овочі та зелень", "Гриби", "Готова кулінарія",
            "М'ясо", "Птиця", "М'ясні напівфабрикати", "Ковбасні вироби та копченості",
            "Риба та морепродукти", "Молоко та вершки", "Кисломолочні продукти",
            "Масло та маргарин", "Сири та сирні продукти", "Яйця", "Хліб",
            "Здобна випічка", "Кондитерські вироби", "Солодощі та снеки",
            "Крупи та бобові", "Макаронні вироби", "Борошно та інгредієнти для випічки",
            "Рослинна олія, соуси та спеції", "Консервація", "Сухі сніданки",
            "Підсолоджувачі", "Кава", "Чай", "Какао та гарячий шоколад",
            "Вода", "Безалкогольні напої", "Алкогольні напої",
            "Напівфабрикати", "Заморожені продукти", "Морозиво та лід"
        };

        var catMap = new Dictionary<string, int>();
        foreach (var name in categoryNames)
        {
            var cat = new Category { name = name };
            repository.AddCategory(cat);
            catMap[name] = cat.id;
        }

        /////////////////////////////////////////////////////////////////////////////////
        // 4. SEED PRODUCTS & PRODUCT INFOS
        /////////////////////////////////////////////////////////////////////////////////
        Product CreateProd(string name, string catName, int count, decimal price, string comp, int cal, string storage)
        {
            var p = new Product { name = name, category_id = catMap[catName], count = count, price = price };
            p.SetInfo(comp, cal, storage);
            repository.AddProduct(p);
            return p;
        }

        var p1 = CreateProd("Яблука Голден", "Фрукти та ягоди", 150, 38.90m, "100% яблука", 52, "Від +2°C до +4°C");
        var p2 = CreateProd("Банани Еквадор", "Фрукти та ягоди", 200, 64.50m, "100% банани", 89, "Від +12°C до +14°C");
        var p3 = CreateProd("Лохина (упаковка)", "Фрукти та ягоди", 40, 149.00m, "Ягоди лохини свіжі", 39, "Від 0°C до +4°C");
        var p4 = CreateProd("Помідори Черрі", "Овочі та зелень", 80, 89.90m, "Помідори", 18, "Від +10°C до +15°C");
        var p5 = CreateProd("Огірки Естафета", "Овочі та зелень", 120, 95.00m, "Огірки", 15, "Від +8°C до +10°C");
        var p6 = CreateProd("Печериці свіжі", "Гриби", 50, 84.00m, "Гриби печериці", 22, "Від +2°C до +4°C");
        CreateProd("Свинина (вирізка)", "М'ясо", 25, 249.00m, "Свинина", 12, "Від 0°C до +2°C");
        var p8 = CreateProd("Філе куряче Наша Ряба", "Птиця", 60, 179.90m, "М'ясо курчати-бройлера", 113, "Від 0°C до +2°C");
        var p9 = CreateProd("Ковбаса Лікарська", "Ковбасні вироби та копченості", 35, 165.00m, "Свинина, яловичина, яйця, молоко, спеції", 257, "Від 0°C до +6°C");
        var p10 = CreateProd("Стейк лосося охолоджений", "Риба та морепродукти", 15, 420.00m, "Сьомга атлантична", 142, "Від 0°C до +2°C");
        var p11 = CreateProd("Молоко Яготинське 2.6%", "Молоко та вершки", 100, 46.50m, "Молоко коров'яче незбиране, молоко знежирене", 53, "Від +2°C до +6°C");
        var p12 = CreateProd("Кефір Галичина 1%", "Кисломолочні продукти", 45, 42.90m, "Молоко коров'яче, закваска на кефірних грибках", 36, "Від +2°C до +6°C");
        var p13 = CreateProd("Масло Селянське 73%", "Масло та маргарин", 80, 88.50m, "Вершки з коров'ячого молока", 661, "Від -5°C до +5°C");
        var p14 = CreateProd("Сир Твердий Комо Канторі", "Сири та сирні продукти", 30, 115.00m, "Молоко коров'яче, сіль, закваска, фермент", 345, "Від -4°C до +6°C");
        var p15 = CreateProd("Яйця курячі Ясенсвіт 10 шт", "Яйця", 200, 72.00m, "Яйця курячі харчові", 157, "Від 0°C до +20°C");
        CreateProd("Хліб Бородінський нарізаний", "Хліб", 40, 34.50m, "Борошно житнє, вода, солод, сіль, коріандр", 208, "При температурі не нижче +6°C");
        var p17 = CreateProd("Батон Київський", "Хліб", 55, 28.90m, "Борошно пшеничне, вода, дріжджі, цукор, сіль", 262, "При температурі не нижче +6°C");
        var p18 = CreateProd("Торт Празький ROSHEN", "Кондитерські вироби", 10, 485.00m, "Цукор, масло, згущене молоко, какао, яйця", 412, "Від +2°C до +6°C");
        var p19 = CreateProd("Гречка Сквірянка 1 кг", "Крупи та бобові", 120, 36.90m, "Крупа гречана ядриця", 335, "У сухому прохолодному місці");
        var p20 = CreateProd("Спагетті Barilla n.5", "Макаронні вироби", 90, 68.00m, "Борошно з твердих сортів пшениці, вода", 359, "У сухому місці");
        var p21 = CreateProd("Олія соняшникова Олейна 850 мл", "Рослинна олія, соуси та спеції", 150, 69.50m, "Олія соняшникова рафінована", 899, "У захищеному від світла місці");
        var p22 = CreateProd("Кава в зернах Lavazza Oro 1 кг", "Кава", 40, 780.00m, "100% Арабіка", 2, "У сухому прохолодному місці");
        var p23 = CreateProd("Чай чорний Lipton Yellow Label", "Чай", 85, 74.00m, "Чай чорний байховий", 1, "У сухому місці без сторонніх запахів");
        var p24 = CreateProd("Вода Моршинська слабогазована 1.5л", "Вода", 300, 24.50m, "Вода мінеральна природна", 0, "Від +5°C до +25°C");
        var p25 = CreateProd("Coca-Cola 2л", "Безалкогольні напої", 180, 56.90m, "Вода, цукор, діоксид вуглецю, барвник, кофеїн", 42, "Від 0°C до +20°C");
        var p26 = CreateProd("Пельмені Три Ведмеді Фірмові 800г", "Заморожені продукти", 65, 159.00m, "Борошно, м'ясо (свинина, яловичина), цибуля, сіль", 245, "При температурі -18°C");
        var p27 = CreateProd("Морозиво Хрещатик Пломбір", "Морозиво та лід", 110, 38.00m, "Молоко, вершкове масло, цукор, ванілін", 227, "При температурі -18°C");

        /////////////////////////////////////////////////////////////////////////////////
        // 5. SEED HISTORICAL PAID RECEIPTS
        /////////////////////////////////////////////////////////////////////////////////
        void CreatePaidReceipt(Customer c, Shop s, DateTime time, params (Product prod, int count)[] lines)
        {
            var r = new Receipt { time = time, customer_id = c.id, shop_id = s.id, customer = c, shop = s };
            foreach (var (prod, cnt) in lines)
                r.AddItem(prod.id, cnt, prod.price);
            r.Pay();
            repository.AddReceipt(r);
            repository.UpdateReceipt(r);
        }

        CreatePaidReceipt(customers[0], shops[0], DateTime.Now.AddDays(-2), (p1, 2), (p4, 1), (p8, 1));
        CreatePaidReceipt(customers[1], shops[1], DateTime.Now.AddDays(-1), (p11, 2), (p13, 1), (p17, 1), (p9, 1));
        CreatePaidReceipt(customers[2], shops[2], DateTime.Now.AddHours(-3), (p24, 6), (p25, 2), (p27, 3));
        CreatePaidReceipt(customers[3], shops[3], DateTime.Now.AddDays(-5), (p15, 1), (p19, 2), (p20, 3), (p21, 1), (p14, 1));
        CreatePaidReceipt(customers[4], shops[0], DateTime.Now.AddDays(-1), (p22, 1), (p18, 1), (p23, 1));
        CreatePaidReceipt(customers[5], shops[4], DateTime.Now.AddHours(-1), (p26, 2), (p12, 1));
        CreatePaidReceipt(customers[6], shops[1], DateTime.Now.AddDays(-10), (p10, 2), (p3, 1), (p5, 1), (p6, 1));
    }
}