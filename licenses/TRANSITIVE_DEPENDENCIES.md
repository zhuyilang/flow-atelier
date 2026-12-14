# 传递依赖开源许可证完整清单（SBOM）

本文件由脚本自动扫描后端 src/FlowAtelier.Server/obj/project.assets.json 与前端 web/node_modules/ 生成，覆盖本项目全部**直接依赖与传递依赖（库所引用的库）**。

## 一、后端 .NET / NuGet 全部依赖（共 18 个）

| 包名 | 版本 | 许可证 | 版权声明 | 来源 |
|---|---|---|---|---|
| BCrypt.Net-Next | 4.0.3 | MIT / See NuGet | 2006-2021 Chris McKee, Ryan D. Emerl, Damien Miller | https://www.nuget.org/packages/BCrypt.Net-Next/4.0.3 |
| Microsoft.EntityFrameworkCore | 9.0.0 | MIT | © Microsoft Corporation. All rights reserved. | https://docs.microsoft.com/ef/core/ |
| Microsoft.EntityFrameworkCore.Abstractions | 9.0.0 | MIT | © Microsoft Corporation. All rights reserved. | https://docs.microsoft.com/ef/core/ |
| Microsoft.EntityFrameworkCore.Analyzers | 9.0.0 | MIT | © Microsoft Corporation. All rights reserved. | https://docs.microsoft.com/ef/core/ |
| Microsoft.EntityFrameworkCore.InMemory | 9.0.0 | MIT | © Microsoft Corporation. All rights reserved. | https://docs.microsoft.com/ef/core/ |
| Microsoft.EntityFrameworkCore.Relational | 9.0.0 | MIT | © Microsoft Corporation. All rights reserved. | https://docs.microsoft.com/ef/core/ |
| Microsoft.Extensions.DependencyModel | 9.0.0 | MIT | © Microsoft Corporation. All rights reserved. | https://dot.net/ |
| MySqlConnector | 2.4.0 | MIT | Copyright 2016–2024 Bradley Grainger | https://mysqlconnector.net/ |
| Pomelo.EntityFrameworkCore.MySql | 9.0.0 | MIT | Copyright 2025 © Pomelo Foundation | https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql |
| Serilog | 4.2.0 | Apache-2.0 | Copyright © Serilog Contributors | https://serilog.net/ |
| Serilog.AspNetCore | 9.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-aspnetcore |
| Serilog.Extensions.Hosting | 9.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-extensions-hosting |
| Serilog.Extensions.Logging | 9.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-extensions-logging |
| Serilog.Formatting.Compact | 3.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-formatting-compact |
| Serilog.Settings.Configuration | 9.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-settings-configuration |
| Serilog.Sinks.Console | 6.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-sinks-console |
| Serilog.Sinks.Debug | 3.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-sinks-debug |
| Serilog.Sinks.File | 6.0.0 | Apache-2.0 | — | https://github.com/serilog/serilog-sinks-file |

## 二、前端 npm 全部依赖（共 108 个）

| 包名 | 版本 | 许可证 |
|---|---|---|
| @ant-design/colors | 6.0.0 | MIT |
| @ant-design/icons-svg | 4.6.0 | MIT |
| @ant-design/icons-vue | 7.0.1 | MIT |
| @babel/helper-string-parser | 7.29.17 | MIT |
| @babel/helper-validator-identifier | 7.29.17 | MIT |
| @babel/parser | 7.29.19 | MIT |
| @babel/runtime | 7.29.19 | MIT |
| @babel/types | 7.29.18 | MIT |
| @ctrl/tinycolor | 3.6.1 | MIT |
| @emotion/hash | 0.9.2 | MIT |
| @emotion/unitless | 0.8.1 | MIT |
| @esbuild/win32-x64 | 0.25.12 | MIT |
| @jridgewell/sourcemap-codec | 1.6.0 | MIT |
| @rollup/rollup-win32-x64-gnu | 4.71.0 | MIT |
| @rollup/rollup-win32-x64-msvc | 4.71.0 | MIT |
| @simonwep/pickr | 1.8.2 | MIT |
| @types/estree | 1.0.11 | MIT |
| @vitejs/plugin-vue | 5.2.4 | MIT |
| @volar/language-core | 2.4.15 | MIT |
| @volar/source-map | 2.4.15 | MIT |
| @volar/typescript | 2.4.15 | MIT |
| @vue/compiler-core | 3.5.47 | MIT |
| @vue/compiler-dom | 3.5.47 | MIT |
| @vue/compiler-sfc | 3.5.47 | MIT |
| @vue/compiler-ssr | 3.5.47 | MIT |
| @vue/compiler-vue2 | 2.7.16 | MIT |
| @vue/devtools-api | 6.6.4 | MIT |
| @vue/language-core | 2.2.12 | MIT |
| @vue/reactivity | 3.5.47 | MIT |
| @vue/runtime-core | 3.5.47 | MIT |
| @vue/runtime-dom | 3.5.47 | MIT |
| @vue/server-renderer | 3.5.47 | MIT |
| @vue/shared | 3.5.47 | MIT |
| agent-base | 6.0.2 | MIT |
| alien-signals | 1.0.13 | MIT |
| ant-design-vue | 4.2.6 | MIT |
| array-tree-filter | 2.1.0 | MIT |
| async-validator | 4.2.5 | MIT |
| asynckit | 0.4.0 | MIT |
| axios | 1.22.0 | MIT |
| balanced-match | 1.0.2 | MIT |
| brace-expansion | 2.1.8 | MIT |
| call-bind-apply-helpers | 1.0.2 | MIT |
| combined-stream | 1.0.8 | MIT |
| compute-scroll-into-view | 1.0.20 | MIT |
| core-js | 3.51.0 | MIT |
| csstype | 3.2.4 | MIT |
| dayjs | 1.11.23 | MIT |
| de-indent | 1.0.2 | MIT |
| debug | 4.4.3 | MIT |
| delayed-stream | 1.0.0 | MIT |
| dom-align | 1.12.4 | MIT |
| dom-scroll-into-view | 2.0.1 | MIT |
| dunder-proto | 1.0.1 | MIT |
| entities | 7.0.1 | BSD-2-Clause |
| es-define-property | 1.0.1 | MIT |
| es-errors | 1.3.0 | MIT |
| es-object-atoms | 1.1.2 | MIT |
| es-set-tostringtag | 2.1.0 | MIT |
| esbuild | 0.25.12 | MIT |
| estree-walker | 2.0.2 | MIT |
| fdir | 6.5.0 | MIT |
| follow-redirects | 1.16.3 | MIT |
| form-data | 4.0.7 | MIT |
| function-bind | 1.1.2 | MIT |
| get-intrinsic | 1.3.0 | MIT |
| get-proto | 1.0.1 | MIT |
| gopd | 1.2.0 | MIT |
| has-symbols | 1.1.0 | MIT |
| has-tostringtag | 1.0.2 | MIT |
| hasown | 2.0.4 | MIT |
| he | 1.2.0 | MIT |
| https-proxy-agent | 5.0.1 | MIT |
| is-plain-object | 3.0.1 | MIT |
| js-tokens | 4.0.0 | MIT |
| lodash | 4.18.1 | MIT |
| lodash-es | 4.18.1 | MIT |
| loose-envify | 1.4.0 | MIT |
| lucide-vue-next | 0.475.0 | ISC |
| magic-string | 0.30.21 | MIT |
| math-intrinsics | 1.1.0 | MIT |
| mime-db | 1.52.0 | MIT |
| mime-types | 2.1.35 | MIT |
| minimatch | 9.0.9 | ISC |
| ms | 2.1.3 | MIT |
| muggle-string | 0.4.1 | MIT |
| nanoid | 3.3.20 | MIT |
| nanopop | 2.4.2 | MIT |
| path-browserify | 1.0.1 | MIT |
| picocolors | 1.1.1 | ISC |
| picomatch | 4.0.7 | MIT |
| postcss | 8.5.35 | MIT |
| resize-observer-polyfill | 1.5.1 | MIT |
| rollup | 4.71.0 | MIT |
| scroll-into-view-if-needed | 2.2.31 | MIT |
| shallow-equal | 1.2.1 | MIT |
| source-map-js | 1.3.0 | BSD-3-Clause |
| stylis | 4.4.0 | MIT |
| throttle-debounce | 5.0.2 | MIT |
| tinyglobby | 0.2.17 | MIT |
| typescript | 5.7.3 | Apache-2.0 |
| vite | 6.4.6 | MIT |
| vscode-uri | 3.2.0 | MIT |
| vue | 3.5.47 | MIT |
| vue-router | 4.6.5 | MIT |
| vue-tsc | 2.2.12 | MIT |
| vue-types | 3.0.2 | MIT |
| warning | 4.0.3 | MIT |
