# CLAUDE.md

## What this is

BlazorFileUploadService is a small file sharing service written in Blazor. You pick a file, upload
it, and get a download link with a random identifier that you can hand to someone else. The file
itself is written to a folder next to the application, its metadata goes into a SQLite database.

The file input component is a vendored copy of
[BlazorInputFile](https://github.com/SteveSandersonMS/BlazorInputFile) by Steve Sanderson, adapted
to current Blazor. It is not consumed from NuGet, the source lives in this repository.

There is no authentication, no expiry, no quota and no cleanup. Uploaded files stay on disk
forever. Treat this as a demo, not as something to expose to the internet.

## Layout

```
src/BlazorFileUploadService.sln      the only solution, all four projects
src/Directory.Build.props            GenerateDocumentationFile for every project
src/.editorconfig                    formatting and style rules

src/BlazorInputFile/                 Razor class library, the vendored file input component
src/FileUpload.Core/                 Razor class library, everything shared between the hosts:
                                     pages, translations, static web assets, IFileService
src/FileUpload.Server/               Blazor Server host, SQLite, file system, the HTTP API
src/FileUpload.WebAssembly/          Blazor WebAssembly host, talks to that API
```

`FileUpload.Core` carries the two pages the whole application consists of: `Pages/FileUpload.razor`
at route `/` and `Pages/FileDownload.razor` at route `/file/{fileId}`. Each page is a `.razor` file
plus a `*Base` class in the matching `.razor.cs`, wired up with `@inherits`.

## The two hosting models

Both hosts render the same pages out of `FileUpload.Core`, but only the server host owns any data.
The database and the uploaded files live next to the server, and a browser can reach neither native
SQLite interop nor a server file system. That is what `IFileService` in
`FileUpload.Core/Services` is for:

- `FileUpload.Server` implements it as `ServerFileService`, straight onto SQLite and the disk.
- `FileUpload.WebAssembly` implements it as `HttpFileService`, over the server's HTTP API.

So nothing in `FileUpload.Core` may touch a database, a file path or anything else a browser does
not have. Put that in the server, behind `IFileService`.

The API, mapped in `FileUpload.Server/Api/FileApi.cs`:

```
POST api/files?fileName=<name>   the request body is the content, answers 201 and the FileModel
GET  api/files/{id}              the metadata, or 404
GET  api/files/{id}/content      the content, or 404
```

The WebAssembly client is served from its own origin, so it needs the server to allow that origin.
`Cors:AllowedOrigins` in the server's `appsettings.json` is empty by default and the development
settings list the ports its dev server uses. An empty list means no cross origin access at all,
which is the right default for the server host on its own.

Where the client looks for the API is `ApiBaseAddress` in
`src/FileUpload.WebAssembly/wwwroot/appsettings.json`. Without it the client falls back to its own
origin, which only works if something serves both from one place.

## Build and run

```
dotnet build src/BlazorFileUploadService.sln -c Release
dotnet run --project src/FileUpload.Server        https://localhost:5001, http://localhost:5000
dotnet run --project src/FileUpload.WebAssembly   http://localhost:5002, needs the server running
```

The WebAssembly client is useless without the server host: every file it reads or writes goes
through the server's API.

The development certificate is usually not trusted on a fresh machine, and the client calls the API
over https. Either run `dotnet dev-certs https --trust` once, or point `ApiBaseAddress` at
`http://localhost:5000/`.

At runtime the application creates two folders next to its own assembly, so during development they
end up under `bin/<configuration>/<framework>/`:

- `database/files.sqlite`, the SQLite database with one `files` table
- `files/`, the uploaded files under their random names

Both are covered by `.gitignore` (`[Bb]in`, `obj/`), so they never reach the repository.

## Code conventions

From `src/.editorconfig`: CRLF, four spaces, UTF-8, `this.` qualification for fields, properties,
methods and events, file scoped namespaces, braces always, system usings sorted first.

Every `.cs` file starts with the copyright header block used throughout the repository, naming the
file and `company="Hämmer Electronics"`, followed by a `<summary>` for the file.

Every public type and member needs an XML documentation comment. This is not a style preference,
see the build section below.

Usings live in `GlobalUsings.cs` per project. That collides with
`csharp_using_directive_placement=inside_namespace`, which is why those files wrap their content in
`#pragma warning disable IDE0065`. Keep that pragma when you touch them.

## Things that will break the build

All projects set `TreatWarningsAsErrors`, so anything below turns a warning into a failed build:

- `GenerateDocumentationFile` in `Directory.Build.props` plus warnings as errors means a missing XML
  comment on a public member (CS1591) is a build error.
- `dotnet_diagnostic.IDE0005.severity=warning` means an unused using is a build error.
- `NuGetAudit` with `NuGetAuditMode=all` means a newly published advisory for any direct or
  transitive package is a build error, without anybody changing a line of code. Only `NU1803` is
  in `NoWarn`.

A green build is therefore a meaningful statement here, and a build that suddenly fails on an
untouched checkout is usually a fresh advisory, not your change.

## Known quirks

- **`RequiresAspNetWebAssets` in `FileUpload.Server.csproj` must stay.** `_framework/blazor.server.js`
  comes from the `Microsoft.AspNetCore.App.Internal.Assets` package, and the Web SDK only references
  that package when the project itself contains `.razor` files. Every component here lives in
  `FileUpload.Core`, so the heuristic misses. Without the property the script answers 404 and the
  failure is quiet in the worst way: the page still prerenders and looks finished, but no circuit
  ever starts, so nothing reacts to a click.
- **The shared memory path in `BlazorInputFile` is dead.** `SharedMemoryFileListEntryStream.IsSupported`
  looks for `Mono.WebAssembly.Interop.MonoWebAssemblyJSRuntime`, gone since .NET 5, and its
  JavaScript half uses `Blazor.platform` internals that no longer exist either. It always answers
  `false`, so both hosts use `RemoteFileListEntryStream`, which reads the file through ordinary JS
  interop in base64 blocks. That works in the browser too, it is just not the fast path the code
  suggests.
- **SQLite comes from `System.Data.SQLite.Core`, not from the `System.Data.SQLite` meta package.**
  The meta package additionally pulls `System.Data.SQLite.EF6` and therefore `EntityFramework`,
  which nothing here uses and which drags in vulnerable versions of `System.Data.SqlClient` and
  `System.Drawing.Common`. With `NuGetAuditMode=all` that alone fails the build, which is why the
  project used to carry direct references to both of those packages just to pin them to a patched
  version. `Core` makes all of that unnecessary.
- **SQLite must stay on 1.0.x.** Version 2.0.x on NuGet is published by the same owner but is a
  different package: managed assembly only, no native interop, and it P/Invokes `e_sqlite3`
  instead of `SQLite.Interop.dll`. It compiles and then fails at runtime with
  `DllNotFoundException: Unable to load DLL 'e_sqlite3'`. Do not let a package update tool talk you
  into it.
- **The namespace collides with a component name.** The assembly root namespace is `FileUpload` and
  there is a component called `FileUpload`, so inside Razor markup you sometimes have to qualify
  relatively, for example `Helper.FileSizeHelper` instead of `FileUpload.Core.Helper.FileSizeHelper`.
- **`System.IO.File` is aliased to `IoFile`** in `FileUpload.Core/GlobalUsings.cs`, because
  `FileDownloadBase` has a property named `File` that would shadow it.
- **The culture is effectively fixed to de-DE.** `Startup` clears all request culture providers and
  then adds only `CookieRequestCultureProvider`. Nothing in the application ever writes that
  cookie and there is no language switch in the UI, so the default culture wins. The English resx
  files exist but are unreachable without setting the cookie by hand.
- **The upload size limit is removed on purpose.** A middleware in `Startup.Configure` sets
  `IHttpMaxRequestBodySizeFeature.MaxRequestBodySize` to `null` for every request.
- **Uploads are renamed.** The stored name is `Path.GetRandomFileName()` without its dot, keeping
  the original extension. The identifier in the database and in the download link is that random
  name without the extension, so identifier and file name on disk differ by the extension. The
  extension is filtered down to characters that are legal in a file name, because the name comes
  from the caller.
- **The whole file goes through memory on download.** `IFileService.GetFileContent` answers with a
  `byte[]` that is handed to JavaScript to build a blob. The API itself streams, but the download
  page does not. Fine for the sizes this is meant for, not for large files.

## Git

Never use `git commit --amend`, not even for a commit that only exists locally. Write a follow up
commit instead. Versions come from GitVersion, which reads tags sitting on exact commits, and
rewriting a commit moves the tag off it.

## Releasing

Versions come from [GitVersion](https://github.com/GitTools/GitVersion) via the
`GitVersion.MsBuild` package, derived from lightweight tags on `master`. The existing tags are
`1.0.0` through `1.0.6`, each sitting on the release commit itself.

1. Add the new entry at the top of `Changelog.md`, in the format the file already uses.
2. Commit everything that belongs to the release.
3. Set the lightweight tag on that commit: `git tag <version>`.
4. Push the branch and the tag: `git push origin master`, `git push origin <version>`.

Set the tag before you build or publish anything you intend to hand out. Without the tag GitVersion
stamps a prerelease version into the assemblies.

## Writing style

No em dashes and no en dashes (`—`, `–`), neither in code, comments, documentation nor commit
messages. Use a plain hyphen, a comma, a colon, parentheses or a separate sentence.

German text uses real umlauts (`ä ö ü Ä Ö Ü ß`), never `ae oe ue ss`. That includes commit
messages. If an environment mangles them, fix the encoding, for example
`git commit -F <utf8 file>` instead of `-m`.
