# Tekin store

Online shop for Tekin Hardware & Interio. ASP.NET Core 10 MVC, EF Core 10, SQL Server.

## Run it

You need the .NET 10 SDK and SQL Server. LocalDB, which comes with Visual Studio, works as is.

    dotnet user-secrets set "Admin:Password" "choose-a-strong-one"
    dotnet dev-certs https --trust
    dotnet run

Open https://localhost:7180. The first run creates the `TekinStore` database, its tables and the sample catalogue.
The admin area is at `/admin`. Sign in with `admin@tekin.local` and the password you chose. If you skip the
password step, a random one is printed once in the console.

For another SQL Server, change `ConnectionStrings:Store` in `appsettings.json`.
To create the tables by hand, run `database/schema.sql` and set `Database:AutoMigrate` to `false`.

## Before you open the shop

- [ ] Prices, MRPs, stock, finishes, pack sizes and the TEKIN5 code are samples. Change them in `/admin`.
- [ ] Add product photos in `/admin/products`. Until then the shop shows drawings.
- [ ] Check the descriptions, and which models have a euro cylinder or a traditional key.
- [ ] Read the five pages in `Views/Home/Policies`. They are drafts.
- [ ] Check phone, WhatsApp, address, email and GSTIN under `Store` in `appsettings.json`.
- [ ] Set `Store:DemoMode` to `false`. This removes the yellow notice.
- [ ] Set the connection string and `Admin:Password` as environment variables on the server.
- [ ] Behind a proxy or load balancer, set up forwarded headers, or the form limit treats all visitors as one.
- [ ] Save data protection keys somewhere permanent, or carts and sign-ins are lost on redeploy.

## Not included

- Online card or UPI payment. Orders are cash on delivery, or UPI/bank transfer confirmed by phone.
- Email or SMS messages. New orders and enquiries show in `/admin`.

## Where things are

| Change | File |
| --- | --- |
| Announcements, promo, reels, marketplaces, press links | `appsettings.json`, `Store` |
| Colours and layout | `wwwroot/css/site.css` |
| Lock drawings | `Services/LockDrawing.cs` |
| Cart, offers, stock | `Services/CartService.cs`, `Services/OrderService.cs` |
| First-run catalogue | `Data/Seed.cs` |
