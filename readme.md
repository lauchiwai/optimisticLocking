
# Optimistic Locking Example with ASP.NET Core

This is a sample project demonstrating how to implement optimistic locking using Entity Framework Core. Optimistic locking is a strategy for handling concurrent data access conflicts, ensuring data consistency through version control mechanisms.

## Features

- ✅ Complete product CRUD operations
- 🔒 Optimistic locking implementation to prevent concurrent update conflicts
- 📦 Inventory deduction functionality with built-in retry mechanism
- 🚀 RESTful API design
- ⚡ Entity Framework Core integration
- 🎯 Clear error handling and logging

## Technology Stack

- **Backend Framework**: ASP.NET Core
- **ORM**: Entity Framework Core
- **Language**: C#
- **Database**: SQL Server

## Quick Start

### Prerequisites

- .NET 8.0
- Database server (SQL Server recommended)

### Installation Steps

1. **Clone the project**

git clone https://github.com/lauchiwai/optimisticLocking.git
cd optimisticLocking

2. **Restore NuGet packages**

dotnet restore

3. **Database configuration**
   Configure the database connection in appsettings.json:

{
  "ConnectionStrings": {
    "DefaultConnection": "Server=yourconnectString"
  }
}

4. **Run database migrations**

dotnet ef database update

## API Documentation

| Method | Endpoint                   | Description              |
| ------ | -------------------------- | ------------------------ |
| GET    | /api/products              | Get all products list    |
| GET    | /api/products/{id}         | Get single product by ID |
| POST   | /api/products/create       | Create new product       |
| PUT    | /api/products/update       | Update existing product  |
| DELETE | /api/products/delete/{id}  | Delete product           |
| POST   | /api/products/stock/reduce | Reduce product stock     |



# Optimistic Locking Example with ASP.NET Core

這是一個展示如何使用 Entity Framework Core 實現樂觀鎖定的範例專案。樂觀鎖定是一種處理並行資料存取衝突的策略，透過版本控制機制來確保資料一致性。

## 功能特色

- ✅ 完整的產品 CRUD 操作
- 🔒 樂觀鎖定實現，防止並行更新衝突
- 📦 庫存扣減功能，內建重試機制
- 🚀 RESTful API 設計
- ⚡ Entity Framework Core 整合
- 🎯 清晰的錯誤處理與日誌記錄

## 技術棧

- **後端框架**: ASP.NET Core
- **ORM**: Entity Framework Core
- **語言**: C#
- **資料庫**: SQL Server

## 快速開始

### 前置需求

- .NET 8.0
- 資料庫伺服器 (SQL Server 推薦)

### 安裝步驟

1. **克隆專案**

git clone https://github.com/lauchiwai/optimisticLocking.git
cd optimisticLocking

2. **還原 NuGet 套件**

dotnet restore

3. **資料庫設定**
   在 appsettings.json 中設定資料庫連線：

{
  "ConnectionStrings": {
    "DefaultConnection": "Server=yourconnectString"
  }
}

4. **執行資料庫遷移**

dotnet ef database update

## API 文件

| 方法   | 端點                       | 描述                 |
| ------ | -------------------------- | -------------------- |
| GET    | /api/products              | 取得所有產品列表     |
| GET    | /api/products/{id}         | 根據 ID 取得單一產品 |
| POST   | /api/products/create       | 建立新產品           |
| PUT    | /api/products/update       | 更新現有產品         |
| DELETE | /api/products/delete/{id}  | 刪除產品             |
| POST   | /api/products/stock/reduce | 扣減產品庫存         |
