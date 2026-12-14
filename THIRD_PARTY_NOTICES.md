# 第三方开源类库与许可证履行台账（THIRD_PARTY_NOTICES）

本项目严格遵守课程第 8.1.4 条与第 11.1 条关于外部开源代码的合规要求，以下列明全部引入的开源项目与类库的来源、版本、许可证类型及本项目履行方式。

## 一、核心绘图内核

| 项目名称 | 版本 | 官方仓库地址 | 许可证 | 许可证核心义务 | 本项目履行方式 |
|---|---|---|---|---|---|
| **draw.io** (`jgraph/drawio`) | 自托管源码版 | https://github.com/jgraph/drawio | **Apache-2.0** | 1. 保留 `LICENSE` 与 `NOTICE`；<br>2. 对源码的修改须注明修改说明；<br>3. 不得侵犯商标权。 | 在 `third-party/drawio/` 完整保留官方源码、`LICENSE`、`NOTICE`，并在 `third-party/drawio/MODIFICATIONS.md` 记录离线裁剪配置与参数；系统后端静态挂载 `/drawio` 供内网离线运行。 |

## 二、后端开源类库（.NET / ASP.NET Core）

| 类库名称 | 版本 | 来源 | 许可证 | 履行方式 |
|---|---|---|---|---|
| **ASP.NET Core / Entity Framework Core** | 9.0.0 / net10.0 | https://github.com/dotnet/efcore | **MIT** | 保留版权与 MIT 许可声明于本台账 |
| **Pomelo.EntityFrameworkCore.MySql** | 9.0.0 | https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql | **MIT** | 保留版权与 MIT 许可声明于本台账 |
| **BCrypt.Net-Next** | 4.0.3 | https://github.com/BcryptNet/bcrypt.net | **MIT** | 用于用户密码加盐哈希（T5），保留 MIT 许可声明 |
| **Serilog.AspNetCore** | 9.0.0 | https://github.com/serilog/serilog-aspnetcore | **Apache-2.0** | 用于结构化运行日志，保留 Apache-2.0 版权与许可声明 |
| **xUnit** | 2.9.2 | https://github.com/xunit/xunit | **Apache-2.0** | 仅用于自动化集成测试工程 `FlowAtelier.Tests` |

## 三、前端开源类库（Vue 3 + TypeScript）

| 类库名称 | 版本 | 来源 | 许可证 | 履行方式 |
|---|---|---|---|---|
| **Vue** | ^3.5.13 | https://github.com/vuejs/core | **MIT** | 保留版权与 MIT 许可声明 |
| **Vue Router** | ^4.5.0 | https://github.com/vuejs/router | **MIT** | 保留版权与 MIT 许可声明 |
| **Ant Design Vue** | ^4.2.6 | https://github.com/vueComponent/ant-design-vue | **MIT** | 通过 `ConfigProvider` 定制 Warm Atelier 主题，保留 MIT 声明 |
| **Lucide Vue Next** | ^0.475.0 | https://github.com/lucide-icons/lucide | **ISC** | 保留 ISC 版权与许可声明 |
| **Axios** | ^1.7.9 | https://github.com/axios/axios | **MIT** | 保留版权与 MIT 许可声明 |
| **Day.js** | ^1.11.13 | https://github.com/iamkun/dayjs | **MIT** | 用于全站统一 `YYYY-MM-DD HH:mm` 时间格式，保留 MIT 声明 |
| **Vite** | ^6.0.5 | https://github.com/vitejs/vite | **MIT** | 开发与构建工具，保留 MIT 声明 |

## 四、合规自查声明

- 本项目**未引入**任何 GPL / AGPL 传染性许可证类库。
- 本项目**未使用**任何商业破解组件、在线 CDN 字体/图标或第三方在线存储服务。
