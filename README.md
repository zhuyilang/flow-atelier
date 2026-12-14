# Atelier Flow — 在线流程图管理系统

> .NET 平台技术期末大作业（第二题：在线流程图管理系统）

## 项目简介

基于 **ASP.NET Core + MySQL (EF Core) + Vue 3 + Ant Design Vue（Warm Atelier 温润纸感定制主题）** 实现的封闭式个人在线流程图管理系统。

- **账号与权限底座（RBAC0）**：原样复用实验六 `Identity` 认证与授权类库，通过 `IDbContextFactory` 对接 MySQL 数据库，严格落实三类内置角色（`Guest` / `User` / `Admin`）与 11 个标准权限点，并实现三道安全校验（端点级 `[RequirePermission]`、方法体内资源归属校验、匿名分享 Token 三项校验）。
- **图文档完整生命周期**：新建、导入 `.drawio`、编辑保存（R6 乐观锁并发覆盖提示）、重命名、另存副本、文件夹组织（R9 删文件夹图移至根目录）、最近 20 版快照与无损回滚（R7）、30 天回收站（R8）、只读分享链接与协作者授权/所有权转交（R2–R5）、PNG/SVG/`.drawio` 导出（T8）。
- **开源合规**：详见 [THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md)。

## 目录结构

```text
├── FlowAtelier.slnx               # .NET 解决方案
├── src/
│   ├── Identity/                  # 原样复用实验六 RBAC0 认证授权底座
│   ├── FlowAtelier.Server/        # ASP.NET Core Web API 服务端
│   └── FlowAtelier.Tests/         # xUnit 自动化集成测试
├── web/                           # Vue 3 + TypeScript + Ant Design Vue 前端
├── docs/                          # RBAC 架构速查与设计文档
├── prototypes/                    # 4 套前端风格交互原型（选定方案二）
└── THIRD_PARTY_NOTICES.md         # 开源类库与许可证履行台账
```

## 快速启动

### 1. 运行后端与测试

```powershell
# 运行自动化集成测试
dotnet test FlowAtelier.slnx

# 启动后端（默认连接 appsettings.json 中的 MySQL；也可加 --Database:Provider=InMemory 内存演示）
dotnet run --project src/FlowAtelier.Server/FlowAtelier.Server.csproj -- --urls http://localhost:5000
```

### 2. 运行前端

```powershell
cd web
npm install
npm run dev
```

### 3. 预设测试账号

| 角色 | 用户名 | 密码 |
|---|---|---|
| 系统管理员 (`Admin`) | `admin` | `Admin@123` |
| 注册用户 (`User`) | `alice` | `User@123` |
| 注册用户 (`User`) | `bob` | `User@123` |
