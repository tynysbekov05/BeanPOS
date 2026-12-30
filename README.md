# Bean POS | CPE 317 Visual Programming

Bean is a single-register coffee shop application. It records sales in whole KZT. It does not process card payments.

## Run

Demo account **admin** with password **Coffee123**. Use this password for the demo only. The initial password is visible in the seed code. SQLite stores a random salt and a PBKDF2 hash. This classroom project has one staff account and no role management.

* Windows x64 — extract the entire release ZIP and run Windows.exe. To build, open Bean.sln with .NET 10 desktop development installed. Set Windows as the startup project or run `dotnet run --project Windows`. The WinForms controls are built in C# at runtime.
* macOS Apple Silicon — open BeanPOS.app on the prepared Mac with .NET 10. To build the additional Avalonia client, run `dotnet run --project Mac`. First builds from source require NuGet access.
* Automated checks on Mac — `dotnet run --project Checks`. These use temporary databases and Avalonia Headless. They do not test the WinForms window.

The database is created automatically under the .NET LocalApplicationData folder in BeanPOS/bean.db. Each machine has its own file. Sales persist between launches. Unfinished carts live in memory. Reports combine all historical sales by saved product name. Reusing a name combines those sales.

## Read the code

1. Core/Cart.cs holds the current order and calculates the amount.
2. Windows/Form1.cs handles clicks. Form1.Layout.cs creates controls and catches errors.
3. Core/Shop.cs opens SQLite, creates the schema, authenticates staff and runs parameterized SQL.
4. Mac/Program.cs and Mac/Pages.cs provide a separate demo interface using the same Core project.

## Data model

A category has many products. A user can create many orders. An order has many order lines. Each line records a product reference, name, price and quantity. Deleting a product clears its reference in existing lines. Their names and prices remain. SQLite blocks deletion of categories that contain products.

## Course topics and testing

The project applies CPE 317 lessons on WinForms events and input validation (06–07) and SQLite CRUD operations (10–11). The Windows build compiled on macOS. The WinForms interface still needs a live test on Windows.
