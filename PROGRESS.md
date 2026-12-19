# Tiến độ
Hiện tại: Tuần 2, Ngày 6

## Đã hoàn thành
- Ngày 0 — Chuẩn bị môi trường
- Ngày 1 - dotnet CLI
- Ngày 2 - SDK-style csproj & TFM
- Ngày 3 - NuGet & quản lý dependency
- Ngày 4 - Domain code + test, làm quen C# hiện đại
- Ngày 5 - Tổng kết tuần 1 + nullable reference types cho nghiêm túc
- Ngày 6 - Generic Host + Worker
- Ngày 7 - Dependency Injection (phần 1: cơ chế)
- Ngày 8 — Dependency Injection (phần 2: pattern & bẫy)
- Ngày 9 — Configuration & Options pattern
- Ngày 10 - Logging có cấu trúc
- Ngày 11 — WebApplication & middleware pipeline
- Ngày 12 — Routing & Controllers
- Ngày 13 — Model binding, validation, System.Text.Json
- Ngày 14 — Filters, exception handling, HttpContext
- Ngày 15 — Testing ASP.NET Core
- Ngày 16 — DbContext & code-first
- Ngày 17 — Migrations
- Ngày 18 — Query: những chỗ EF6 và EF Core khác nhau nhất
- Ngày 19 — Change tracking, transaction, concurrency
- Ngày 20 — Database-first & cắm EF Core vào API

## Câu hỏi còn treo
(những chỗ chưa hiểu, chưa giải quyết)
1. Vì sao dotnet build không cần Visual Studio, trong khi msbuild của .NET Framework thì gắn với VS?
<br>
MSBuild của .Net framework ban đầu ship cùng bản thân Framework (C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe) — tức là một tính năng của máy, cài qua Windows Update, một bản duy nhất. Từ MSBuild 15 (VS 2017) nó chuyển vào thành component của VS, và cách duy nhất để có nó là cài VS Build tools. 
<br>
.NET SDK đảo ngược đúng chỗ đó, SDK là artifact tự chứa và version được, bên trong nó có MSBuild, compiler, Nuget Client, dotnet CLI, template engine, cài nhiều bản cạnh nhau được, pin theo repo được(global.json)

2. Microsoft.NETCore.App và Microsoft.AspNetCore.App khác nhau chỗ nào, và vì sao lại tách ra?
<br>
Microsoft.NETCore.App là base shared framework: CLR, GC, JIT, và toàn bộ BCL (System.* — collections, threading, System.Net.Http, IO...). Mọi app .NET đều cần nó, trên mọi OS.
<br>
Microsoft.AspNetCore.App là một framework xếp lớp lên trên base đó, chứa Microsoft.AspNetCore.* (Kestrel, routing, MVC, authentication...) cộng phần lớn Microsoft.Extensions.* (DI, Configuration, Logging — nền của tuần 2).
<br>

---
Vì sao tách:
1. Hướng phụ thuộc phải một chiều. Base framework phải chạy được ở mọi nơi: Linux container, Alpine, mobile, IoT. Nếu web stack nằm trong base thì một console app hay worker service cũng phải mang theo Kestrel và MVC. Tách ra thì app nào dùng gì trả tiền cho cái đó.<br>
2. Server trở thành thứ thay được. ASP.NET Framework không tách được vì System.Web bị hàn chặt vào mô hình hosting của IIS. ASP.NET Core là một layer với server có thể thay: Kestrel, IIS in-process, HTTP.sys, hoặc TestServer. Đúng cái này là lý do ngày 15 bạn test được cả API trong process, không cần deploy — điều bất khả với Web API 2.<br>
3. HttpContext.Current chết ở đây, không phải vì Microsoft chưa làm. Ambient static context chỉ hợp lý khi có duy nhất một hosting model để bám vào. Khi ASP.NET Core là một layer với server thay được và app có thể chạy nhiều host trong cùng process (chính là lúc chạy integration test), một static request context là thiết kế sai — không phải feature bị thiếu.<br>
4. Và ASP.NET Core có thể ship bên trong app bạn (self-contained), thay vì phải cài lên server trước.
---

3. Khi nào cần netstandard2.0 khi migration project từ .Net Framework lên .Net 10?<br>
Đáp án nằm ở giai đoạn giữa của migration. Bạn không chuyển 10 project trong một đêm, nên sẽ có nhiều tháng solution ở trạng thái lai:

| Project | NET version | note |
| --- | --- | --- |
| MiniCrm.Web      |  → net48    |  (chưa chuyển, còn System.Web) |
| MiniCrm.Jobs     |  → net48    |  (chưa chuyển) |
| MiniCrm.NewApi   |  → net10.0  |  (đã chuyển) |
| MiniCrm.Common   |  → ???      |  ← cả 3 project trên đều reference |

MiniCrm.Common target gì? Không thể net48 — project net10.0 không reference được. Không thể net10.0 — project net48 không reference được. Còn đúng hai lựa chọn:

netstandard2.0 — một assembly duy nhất, cả hai bên dùng được<br>
Multi-target net48;net10.0 — hai assembly, mỗi bên lấy bản của mình<br>

Chọn cái nào: netstandard2.0 đơn giản hơn nhưng bị khoá ở C# ~7.3 và không dùng được Span<T>, IAsyncEnumerable, nullable annotation đầy đủ. Multi-target phức tạp hơn nhưng nhánh net10.0 được hưởng trọn C# 14. Với project dùng chung nhiều và sống lâu, multi-target đáng công hơn.<br>
netstandard2.0 bắt buộc khi assembly được tiêu thụ như một file mà bên tiêu thụ không có cơ chế chọn TFM — <Reference> + HintPath, plugin load theo thư mục, host bên thứ ba, Roslyn analyzer. Khi bên tiêu thụ là ProjectReference hoặc PackageReference thì nó không bắt buộc, chỉ là lựa chọn rẻ hơn multi-targeting: đổi chi phí build và #if lấy việc bị khoá ở mẫu số chung API và C# 7.3. Như vậy tùy vào project MiniCrm.Common, với case này, câu trả lời trung thực là: đây là đánh đổi chi phí, không phải ràng buộc kỹ thuật. netstandard2.0 cho library nhỏ, ổn định, ít API; multi-target cho library lớn, sống lâu, và bạn muốn nhánh mới hưởng C# 14.<br>

4. Khi nào AddSingleton<IFoo, Foo>() và AddSingleton<IFoo>(sp => new Foo(...)) khác nhau?<br>
Mặc định nên dùng AddSingleton<IFoo, Foo>() vì nó rõ ràng, được validate lúc build, hỗ trợ open generic và TryAddEnumerable.<br>
Chỉ chuyển sang factory khi cần: forward một instance sang nhiều interface, truyền tham số không có trong DI, chọn implementation theo runtime, hoặc tạo object qua builder hay static method. Khi đã dùng factory, ưu tiên `ActivatorUtilities.CreateInstance` thay vì `new` thủ công để giảm coupling. Ngoài ra, đừng bao giờ resolve service scoped bên trong factory của singleton.<br>

5. Vì sao library nên dùng TryAdd còn app thì dùng Add?<br>
Library chỉ cung cấp giá trị mặc định nên dùng `TryAdd` để không đè lựa chọn của app và không bị trùng khi gọi nhiều lần, còn app là người quyết định cuối cùng nên dùng `Add` để ý định rõ ràng và không bị bỏ qua âm thầm.<br>

6. Captive dependency là gì, vì sao nguy hiểm<br>
Captive dependency xảy ra khi một service có vòng đời dài “bắt giữ” một service có vòng đời ngắn hơn. Trường hợp điển hình là một Singleton nhận một Scoped (hoặc Transient) qua constructor. Singleton chỉ được tạo một lần, nên dependency bên trong nó cũng bị giữ suốt đời ứng dụng, dù nó được thiết kế để sống ngắn.<br>
Ví dụ: EmailSender (Singleton) inject AppDbContext (Scoped). Điều này nguy hiểm vì những lý do sau:<br>

- Không an toàn luồng: DbContext không thread-safe. Khi bị dùng chung cho mọi request đồng thời, nó sẽ gây exception hoặc làm hỏng dữ liệu.<br>
- Dữ liệu cũ: change tracker tích lũy entity mãi mãi, nên bạn đọc phải dữ liệu đã lỗi thời.<br>
- Rò rỉ bộ nhớ: object không bao giờ được giải phóng theo scope.<br>
- Object đã bị dispose: nếu scope gốc bị dispose, Singleton vẫn giữ tham chiếu và gây ObjectDisposedException sau này.<br>
- Bug ngầm: mọi thứ thường chạy ổn trên máy dev nhưng hỏng khi chịu tải thật.<br>

Cách phòng tránh: bật ValidateScopes và ValidateOnBuild. Môi trường Development đã bật sẵn hai tùy chọn này, giúp lỗi lộ ra sớm. Nếu Singleton thật sự cần một Scoped service, hãy inject IServiceScopeFactory và tạo scope ngắn mỗi lần dùng.<br>

7. Bốn nguồn config theo thứ tự ưu tiên<br>
Với CreateApplicationBuilder, nguồn nạp sau sẽ ghi đè nguồn nạp trước. Từ thấp đến cao:<br>

- appsettings.json<br>
- appsettings.{Environment}.json, ví dụ appsettings.Production.json<br>
- Biến môi trường (environment variables)<br>
- Tham số dòng lệnh (command-line args), có ưu tiên cao nhất<br>

Ngoài ra, User Secrets được chèn giữa bước 2 và 3, nhưng chỉ khi chạy ở môi trường Development. <br>

8. Vì sao IOptionsSnapshot không dùng được trong Singleton<br>
IOptionsSnapshot<T> được đăng ký với vòng đời Scoped. Nó tính lại giá trị options một lần cho mỗi scope (mỗi request), nhờ đó phản ánh thay đổi config giữa các request. Inject nó vào Singleton chính là một captive dependency như ở câu 6:<br>

- Khi scope validation bật, container ném InvalidOperationException với nội dung “Cannot consume scoped service ... from singleton”.<br>
- Kể cả khi tắt validation, snapshot sẽ bị đóng băng ở giá trị lúc Singleton được tạo. Như vậy nó mất hẳn lý do tồn tại là cập nhật theo config mới.<br>

Giải pháp là dùng IOptionsMonitor<T>. Nó là Singleton, luôn trả giá trị mới nhất qua CurrentValue, và hỗ trợ OnChange để phản ứng khi config thay đổi. Nếu config không bao giờ đổi lúc runtime, IOptions<T> (Singleton, đọc một lần) là đủ.<br>

9. Vì sao context trước `app.UseRouting` không thấy endpoint của request, còn sau `UseRouting` thì có thể thấy?<br>
Middleware trong .NET 10 được nạp vào theo thứ tự `búp bê Nga` (A→, B→, C→, controller, C←, B←, A←), và `app.UseRouting` gắn endpoint vào context, nên sau `UseRouting` thì context mới thấy được endpoint của request. Đây cũng là lý do vì sao `UseAuthorization` phải sau `UseRouting`<br>

## Bảng đối chiếu .NET Framework → .NET 10




| Khía cạnh | Cũ | Mới | Khác biệt gi |
| --- | --- | --- | --- |
|| .NET Framework 4.6 → 4.7 → 4.8 là in-place update | .NET 10 là side-by-side | .NET Framework: Một máy chỉ có một CLR v4, gắn với OS, cài qua Windows Update <br> .Net 10: Nhiều SDK và nhiều runtime sống cạnh nhau trong C:\Program Files\dotnet\sdk\ và C:\Program Files\dotnet\shared\Microsoft.NETCore.App\. Không còn GAC. Mỗi project tự chọn runtime qua TFM. Cho phép migrate từng project, không all-or-nothing |
|| App .NET Framework 4.6 chỉ chạy được trong Windows container — base image mcr.microsoft.com/dotnet/framework/aspnet nhiều GB, bắt buộc Windows host, license Windows Server cho node chạy nó | App .NET 10 chạy trong Linux container, base image aspnet khoảng 100–200MB, bản chiseled còn nhỏ hơn, host nào cũng được, node pool thường. | Đây thường là lý do kinh doanh thực sự đứng sau quyết định migrate, không phải "C# 14 có cú pháp đẹp hơn". |
|| MSBuild gắn với VS / thư mục Windows | MSBuild nằm trong SDK | Build server không cần cài VS |
|| GAC | Không còn; mọi thứ là package, copy local | Hết chuyện "hoạt động trên máy tôi" vì DLL trong GAC |
|| System.Web là phần của framework | Microsoft.AspNetCore.App là shared framework riêng | HttpContext.Current không phải "chưa port" mà là không tồn tại |
|| .exe là managed assembly, có CLR header, window only | .exe chỉ là một native shim đi tìm runtime, code nằm trong dll | Không có sự tách đôi này thì không có Linux container ở tuần 6. |
|| Assembly resolve tại Runtime — probe GAC rồi bin/ | Assembly resolve tại Build time — graph đã tính sẵn trong deps.json | nên .NET 10 ko có chuyện Could not load file or assembly ... Version=... lúc chạy production |
|| Metadata assembly nằm trong AssemblyInfo.cs, tức là trong source code | Metadata assembly là property, có thể dùng trong CLI dotnet build -p:Version=1.2.3 | Metadata như: AssemblyName, RootNamespace, Version, VersionPrefix, VersionSuffix, AssemblyVersion, FileVersion, InformationalVersion, Company, Product, GenerateAssemblyInfo. Chuyển version từ source thành tham số build là thay đổi nhỏ về mặt cú pháp nhưng xoá hẳn một lớp hack. |
| Danh tính project & solution | `<ProjectGuid>` + `<ProjectTypeGuids>` trong csproj; .sln đầy GUID và NestedProjects |	Sdk="Microsoft.NET.Sdk" xác định loại project; .slnx chỉ liệt kê đường dẫn, không GUID. |Loại project chuyển từ GUID tra bảng sang SDK import lúc evaluate. Bẫy: để sót `<ProjectTypeGuids>` khiến VS cố nạp flavor cũ và không load được project; .vcxproj thì vẫn cần GUID trong reference; vài tool CI đời cũ (SonarQube bản cũ) còn đòi `<ProjectGuid>` |
| Tham chiếu framework | Opt-in từng assembly: `<Reference Include="System.Xml" />`, resolve qua GAC |	Cả framework là một khối, SDK tự thêm FrameworkReference theo `<TargetFramework>` |	Không còn GAC — framework là targeting pack trong packs. Bẫy: `<Reference>` tên trần sót lại cho cảnh báo MSB3245; đừng nhầm ImplicitUsings (sinh global using, tức namespace) với assembly reference — hai tầng độc lập |
| Tham chiếu package | `<Reference>` + `<HintPath>` ..\packages\X.6.0.4\lib\net45\X.dll + packages.config + binding redirect |	`<PackageReference Include="X" Version="13.0.3" />`, restore ghi đường dẫn vào `obj/project.assets.json`; version gom vào `Directory.Packages.props` |	Chuyển từ khai vị trí file sang khai ý định; dependency bắc cầu tự có. Bẫy: HintPath cho DLL rời (vendor SDK) vẫn hợp lệ nhưng không truyền bắc cầu và không tự vào .nupkg khi `dotnet pack` |
| Import props/targets | Tự gõ 2 dòng: Microsoft.Common.props ở đầu, Microsoft.CSharp.targets ở cuối |	Sdk="..." là cú pháp rút gọn của đúng 2 dòng đó (Sdk.props / Sdk.targets) |	Đây là thứ không bị thay thế, chỉ bị giấu đi. Bẫy: thứ tự props-trước/targets-sau vẫn quyết định ai đè ai; Directory.Build.props dừng ở file đầu tiên tìm thấy ngược lên cây thư mục, nhiều tầng phải tự GetPathOfFileAbove để nối |
| Danh sách file & giá trị mặc định |	Liệt kê từng `<Compile Include="Models\Invoice.cs" />`; chép lại mọi default (FileAlignment, WarningLevel, 2 khối Debug/Release) |	Glob ngầm gom **/*.cs; chỉ ghi phần lệch khỏi mặc định — csproj 61 dòng còn 9 |	Đảo từ "khai hết" sang convention-over-configuration; hết merge conflict khi hai người cùng thêm file. Bẫy: glob nhặt cả file bạn không muốn — tắt bằng `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>` (đặt giữa file vẫn hiệu lực, vì property được đánh giá xong hết trước item) |
| Scope validation | ko có | mặc định bật trong môi trường Development khi dùng Host/WebApplication, nhưng tắt ở Production vì lý do hiệu năng | Vì thế có tình huống kinh điển: “trên máy tôi lỗi, lên server thì chạy”. Thực ra trên server nó vẫn sai, chỉ là sai âm thầm. |
| ConfigurationManager.AppSettings["PageSize"], static, trả string | IConfiguration được inject qua DI. Thường không đọc trực tiếp mà bind sang class MiniCrmOptions | Hết static. Có kiểu, test được, override được |
| web.config: một file XML, một nguồn duy nhất | Nhiều provider xếp chồng lên nhau: JSON, env var, user secrets, CLI... | Cùng một key có thể đến từ 5 nơi, nguồn đứng sau thắng |
| Web.Release.config transform, chạy lúc publish | appsettings.{Environment}.json, áp dụng lúc runtime theo biến môi trường | Một bản build chạy được mọi môi trường. Đây chính là điều kiện để Docker ở tuần 6 hoạt động | 
| <connectionStrings> | Section ConnectionStrings ở root + GetConnectionString("X") | Chỉ là quy ước tên key, không phải cơ chế riêng |
| <appSettings file="secrets.config"> để giấu secret khỏi git | User Secrets (dev), env var hoặc vault (production) | |
| Sửa web.config thì app pool restart | reloadOnChange: app đọc lại mà không restart | Chỉ có tác dụng nếu bạn dùng đúng interface |
| | IHttpModule (đăng ký event BeginRequest, AuthenticateRequest...) |	Middleware (app.Use / class có InvokeAsync) |	Event cố định → chuỗi lồng nhau. Thứ tự do code quyết định. Middleware nhìn được cả “trước” lẫn “sau”, và chặn ngang được |
| | IHttpHandler (.ashx, xử lý trọn request) |	Endpoint (MapGet, controller action) hoặc app.Run |	Handler được chọn qua Web.config. Endpoint được chọn qua routing, và metadata của nó lộ ra cho middleware |
| | DelegatingHandler (Web API 2) |	Middleware (phía server) |	Cùng mô hình lồng nhau, nhưng trước đây chỉ chạy bên trong Web API, sau routing. Lưu ý: DelegatingHandler vẫn tồn tại trong .NET 10, nhưng giờ dùng cho HttpClient gọi ra ngoài (Ngày 23) |
| | OWIN/Katana middleware |	Middleware |	Tổ tiên trực tiếp. Khác ở chỗ giờ là pipeline duy nhất, không còn chạy chung với pipeline IIS |
| | Global.asax + WebApiConfig + RouteConfig + <modules> trong Web.config |	Program.cs |	5–6 chỗ gom về 1, chia rõ pha đăng ký và pha pipeline |
| ApiController attribute | ApiController | ControllerBase + [ApiController] | Thiếu [ApiController] thì body bị bỏ qua và validation bị bỏ qua, không báo lỗi gì |
| Action result | IHttpActionResult | IActionResult / ActionResult<T> | ActionResult<T> thay luôn [ResponseType] |
| HttpResponse | Request.CreateResponse(HttpStatusCode.OK, x) | Ok(x), StatusCode(code, x)	| Không cần Request nữa |
| HttpResponseMessage | HttpResponseMessage | IActionResult. Header qua Response.Headers, file qua File(...) | Âm thầm: trả HttpResponseMessage từ action sẽ bị serialize thành JSON ({"version":..,"statusCode":..}) thay vì thành HTTP response. Bản shim tương thích đã bị bỏ từ 3.0 |
| NotFound | throw new HttpResponseException(HttpStatusCode.NotFound) | return NotFound(); | Không còn exception này. Đừng thay bằng throw exception khác, vì nó sẽ thành 500 |
| BadRequest | BadRequest(ModelState) | ValidationProblem(ModelState), hoặc để [ApiController] tự làm | Shape response khác Web API 2 |
| Http Method | Verb suy từ tên method (GetX, PostX) | Bắt buộc [HttpGet], [HttpPost]... | Âm thầm: thiếu attribute thì action khớp mọi verb |
| Route | [RoutePrefix] + [Route] | [Route] trên class + [HttpGet("...")] | |
| Map controller endpoint | config.MapHttpAttributeRoutes() | app.MapControllers()	| |
| Binding data | [FromUri] | [FromQuery] / [FromRoute] | |
| Validation model | ValidateModelAttribute tự viết | Có sẵn trong [ApiController] | Xoá filter cũ, đừng port sang |
| Api config | GlobalConfiguration.Configure(WebApiConfig.Register)	| Program.cs |
| Action name | Tên action GetByIdAsync | Action thực tế tên GetById | nameof(...Async) throw lúc runtime |
| Unit test controller | Mock HttpContextBase, ControllerContext, Request... rất cồng kềnh | new CustomersController(fakeRepo). Controller chỉ là class có constructor injection | |
| Integration test | MVC 5: gần như phải deploy lên IIS Express rồi gọi HTTP. Web API 2: có HttpServer in-memory hoặc Microsoft.Owin.Testing, nhưng đó là pipeline OWIN, khác pipeline chạy thật trên IIS | WebApplicationFactory<Program> chạy đúng Program.cs của bạn: cùng middleware, routing, filter, DI, model binding | Unit test chỉ test một class/hàm, tách biệt khỏi phần còn lại, nên không thể test các middleware, routing, filter, DI, model binding |
| Migration history | EDMX: "Update Model from Database", không có lịch sử schema | Migrations: code là nguồn sự thật, mỗi thay đổi là một file trong Git | Biết chính xác mỗi DB đang ở version nào |
| Code-first | EF6 Code First: model lưu dạng blob trong .resx và __MigrationHistory | Snapshot là file C# đọc được | Conflict giữa các branch merge được bằng tay |
| Add migration | Add-Migration của EF6 cần kết nối DB | migrations add không cần DB | Add migration offline được |
| Migrate khi start app | CreateDatabaseIfNotExists / MigrateDatabaseToLatestVersion (initializer chạy ngầm) | EnsureCreated() / Migrate() gọi tường minh | Không còn chuyện DB tự thay đổi khi app khởi động |
| sql script | Script SQL viết tay gửi DBA | migrations script --idempotent hoặc bundle | Script được sinh từ code, chạy lại an toàn |
| Lazy loading | EF 6 mặc định bật (EDMX) | EF Core mặc định tắt |EF Core phải tường minh load navigation property|
| Gặp method C# không dịch được trong Where | Throw NotSupportedException ("LINQ to Entities does not recognize the method…") | Throw InvalidOperationException ("could not be translated") | EF Core 1.x – 2.x Âm thầm client-evaluate: kéo dữ liệu về rồi lọc trong RAM, chỉ log một warning |
| EDMX | EF6 + EDMX, nguồn sự thật là file XML .edmx | EF Core bỏ hẳn tầng EDM, Nguồn sự thật chỉ còn một, là code | EF Core model compile được, merge được trên git (EDMX conflict là ác mộng), và refactor được bằng IDE |
| Lazy loading | Lazy loading bật sẵn khi navigation virtual | Tắt mặc định. Phải cài package Proxies và opt-in | |


## C# hiện đại
| # | Cũ (.NET Framework / C# 6) | Mới (.NET 10 / C# 14) | Khác biệt |
| --- | --- | --- | --- |
| 1 | class | record = class + code do compiler sinh thêm | Lợi ích: Giảm mã lặp, Dễ so sánh nhanh dữ liệu, Hỗ trợ tốt cho DTO / Snapshot<br> Hại gì: Vi phạm nguyên lý về Entity (Domain-Driven Design) - Một Entity được định nghĩa bởi định danh (Id), chứ không phải bởi các thuộc tính của nó; Lỗi logic khi lưu vào HashSet / Dictionary - vì mã hash sẽ giống nhau cho các đối tượng có cùng property value; Hiệu năng kém hơn khi so sánh lớn|
| 2 | enum | Lưu enum là số thì phải gán số tường minh ngay từ đầu (Email = 1) để ko ai vô tình chèn member vào giữa | Lưu string thì sẽ ít bị hỏng hơn khi có cập nhật |
| 3 | Value object viết tay 30 dòng | record một dòng | Value equality, ToString, with được sinh tự động |
| 4 | Constructor nhiều tham số hoặc nhiều overload | required + init | Tổ hợp được required/optional, 0 constructor |
| 5 | throw ValidationException từ business layer | Result<T> | Khả năng thất bại nằm trong kiểu trả về; domain không biết HTTP |
| 6 | FirstOrDefault() trả null ngầm | Task<Customer?> | Compiler ép caller xử lý null |
| 7 | Dictionary + lock thủ công | ConcurrentDictionary | Không còn tự quản lý lock |
| 8 | Mọi reference type đều có thể null, signature không nói gì | T vs T? + flow analysis | Chỉ có lúc compile, không có check ở runtime |
| 9 | if (x == null) throw new ArgumentNullException(nameof(x)) | ArgumentNullException.ThrowIfNull(x) | Có [NotNull] nên compiler hiểu |
| 10 | Property "bắt buộc" chỉ nhờ ghi chú | required | Thiếu thì lỗi compile |
| 11 | Application_Start | Phần đăng ký trong Program.cs + IHostedService.StartAsync / ApplicationStarted | Tách rõ "đăng ký" và "chạy". Có thứ tự xác định |
| 12 | Application_End | ApplicationStopping → StopAsync → ApplicationStopped | Có token hủy và timeout rõ ràng. Application_End không đảm bảo được gọi |
| 13 | Application_Error | Worker: BackgroundServiceExceptionBehavior. Web: middleware (tuần 3) | 
| 14 | HostingEnvironment.QueueBackgroundWorkItem, IRegisteredObject | BackgroundService | Trong IIS, AppDomain có thể recycle bất cứ lúc nào (idle timeout, recycle định kỳ), nên background work rất mong manh |
| 15 | Windows Service (ServiceBase) | Worker + AddWindowsService() (package Microsoft.Extensions.Hosting.WindowsServices) | Cùng một code chạy được cả dạng console, Windows Service, systemd hay container |
| 16 | System.Timers.Timer khởi tạo trong Global.asax | BackgroundService + PeriodicTimer | Có async, có cancellation, có DI |
| 17 | static ILog log = LogManager.GetLogger(typeof(X)) | ILogger<X> inject qua constructor | Không còn static logger. Logger lấy từ DI nên test thay được |
| 18 | Cấu hình <log4net> trong web.config | Section Logging trong appsettings.json | Dùng chung hệ configuration của Ngày 9, nên override được bằng env var hoặc CLI |
| 19 | Appender (FileAppender, AdoNetAppender…) | Provider (Console, Debug, EventLog… hoặc Serilog làm provider) | MEL chỉ là abstraction. Thư viện (EF Core, ASP.NET Core) log vào cùng một ILogger, còn bạn chọn nơi ghi |
| 20 | log.InfoFormat("Customer {0} created", id) | LogInformation("Customer {CustomerId} created", id) | Placeholder có tên, và tên đó trở thành field trong log | 
| 21 | Trace.WriteLine, Console.WriteLine | Không dùng nữa |
| 22 | LogicalThreadContext.Properties["CorrelationId"] (MDC/NDC) | logger.BeginScope(...) | Đi theo AsyncLocal, xuyên qua await |

## Blocker migration
| Issue | .Net Framework | .Net 10 | Cách sửa |
| --- | --- | --- | --- |
| Encoding.Default | ANSI codepage của hệ thống (trên Windows tiếng Việt: 1258) | Luôn luôn UTF-8 | Codepage không còn built-in. .NET 10 chỉ có sẵn ASCII, UTF-8, UTF-16, UTF-32, Latin1. Mọi codepage kiểu Windows (1258 tiếng Việt, 1252, 932...) không có. Encoding.GetEncoding(1258) sẽ throw lúc runtime, không phải lỗi compile. <br>Cách sửa: thêm package `System.Text.Encoding.CodePages`, rồi đăng ký một lần lúc khởi động<br> `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);` |
| Validation | Response của nó có dạng `{"Message":"The request is invalid.","ModelState":{"request.Email":["..."]}}` | ProblemDetails theo chuẩn RFC 9457 | Ở .NET 10, [ApiController] chạy filter trước action. Nếu ModelState không hợp lệ thì action không bao giờ được gọi, và client nhận. Nếu client cũ đang parse ModelState hoặc Message thì client đó sẽ hỏng. |

## Bẫy âm thầm

| Section | Issue | Cách sửa |
| --- | --- | --- |
| Filter | Filter không làm gì khi body sai validation. Lý do là ModelStateInvalidFilter của [ApiController] có Order = -2000, chạy trước filter của bạn và short-circuit trả 400. Nếu bạn định dùng action filter để audit mọi request, bạn sẽ âm thầm mất các request lỗi validation |  |
| Filter | nếu bạn đăng ký vừa global vừa attribute thì filter sẽ chạy hai lần | |
| Không được nối LINQ sau EXEC | SQL Server không cho bọc một lời gọi stored procedure bên trong query khác, nên thêm bất kỳ operator nào cũng sinh ra SQL sai. Chỗ dễ dính nhất là .FirstOrDefaultAsync(): nó sinh SELECT TOP(1) ... FROM (EXEC ...) và nổ | Cách sửa là gọi AsEnumerable/AsAsyncEnumerable ngay sau FromSql để EF Core không cố compose, hoặc ToListAsync() trước rồi lọc trong bộ nhớ |
| FromSql cần đủ mọi cột của entity, gồm cả RowVersion, CreatedAt | Thiếu một cột là exception. |Proc trả một phần cột thì dùng SqlQuery<T> |
| SQL injection | FromSql($"... {x}") nhận FormattableString nên tự tạo parameter, an toàn. FromSqlRaw($"... {x}") thì nối chuỗi, compile vẫn qua và không có cảnh báo gì | |