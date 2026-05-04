# Zero — Offline-First Shopping List

[![.NET MAUI](https://img.shields.io/badge/.NET%20MAUI-8.0-purple.svg)](https://dotnet.microsoft.com/apps/maui)
[![C#](https://img.shields.io/badge/C%23-12.0-blue.svg)](https://docs.microsoft.com/dotnet/csharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

**Minimal offline-first Android shopping list app built with .NET MAUI, MVVM, and Clean Architecture.**

Zero is a production-quality example of Clean Architecture applied to a mobile app — zero internet dependency, zero cloud accounts, just local SQLite persistence and a clean separation of concerns across Domain, Application, Infrastructure, Presentation, and Mobile layers.

## ✨ Features

- ✅ **Add items** to shopping list
- 🛒 **Tap to mark purchased** (strikethrough visual)
- ❌ **Tap ✕ to delete** individual items
- 🧹 **Batch clear** all purchased items
- 💾 **Local persistence** — data stored in SQLite, no internet required
- 🏗️ **Clean Architecture** — strict layer separation (Domain → Application → Infrastructure)
- 🧪 **Comprehensive tests** — unit tests for all layers with fake implementations

## 🏛️ Architecture

```
Zero.Domain          — Core entities (ShoppingItem)
Zero.Application     — Use case interfaces (IShoppingRepository, IUiDispatcher)
Zero.Infrastructure  — Persistence (JsonShoppingRepository with SQLite)
Zero.Presentation    — ViewModels (MainViewModel with MVVM)
Zero.Mobile          — MAUI UI (XAML, platform-specific code)
Zero.Tests           — Unit tests with fakes (SynchronousUiDispatcher)
```

### Design Decisions

- **Clean Architecture:** Dependency flow is unidirectional (Mobile → Presentation → Application → Domain)
- **MVVM:** UI binds to ObservableCollection in ViewModel; business logic stays testable
- **Repository Pattern:** `IShoppingRepository` abstraction allows swapping JSON/SQLite implementations
- **Dispatcher Abstraction:** `IUiDispatcher` decouples async UI updates from business logic (testable with fakes)

## 🚀 Quick Start

### Prerequisites

- .NET SDK 8.0 or later
- MAUI workload installed

### Installation

```bash
# Install .NET SDK (if not already installed)
curl -fsSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0

# Install MAUI workload
dotnet workload install maui-android

# Verify
dotnet workload list    # must show maui-android
```

### Build & Run

```bash
# Clone the repository
git clone https://github.com/diogooliveira-math/zero-maui.git
cd zero-maui

# Restore dependencies
dotnet restore

# Build
dotnet build

# Run tests
dotnet test

# Deploy to connected Android device/emulator
dotnet build Zero.Mobile/Zero.Mobile.csproj -t:Run -f net8.0-android
```

## 📁 Project Structure

```
zero-maui/
├── Zero.Domain/
│   └── Entities/
│       └── ShoppingItem.cs                 # Core entity with business logic
├── Zero.Application/
│   └── Interfaces/
│       ├── IShoppingRepository.cs          # Persistence abstraction
│       └── IUiDispatcher.cs                # UI thread dispatcher abstraction
├── Zero.Infrastructure/
│   └── Persistence/
│       └── JsonShoppingRepository.cs       # SQLite-backed JSON persistence
├── Zero.Presentation/
│   └── ViewModels/
│       └── MainViewModel.cs                # MVVM ViewModel with INotifyPropertyChanged
├── Zero.Mobile/
│   ├── MauiProgram.cs                      # Dependency injection setup
│   ├── Platforms/Android/                  # Android-specific code
│   └── Views/
│       └── MainPage.xaml(.cs)              # XAML UI + code-behind
├── Zero.Tests/
│   ├── Domain/ShoppingItemTests.cs
│   ├── Infrastructure/JsonShoppingRepositoryTests.cs
│   ├── Presentation/MainViewModelTests.cs
│   └── Fakes/SynchronousUiDispatcher.cs    # Test double for UI dispatcher
└── Zero.sln
```

## 🧪 Testing

```bash
# Run all tests
dotnet test

# Run with coverage (requires coverlet)
dotnet test /p:CollectCoverage=true
```

**Test Coverage:**
- `ShoppingItemTests` — Entity validation (purchased flag, equality)
- `JsonShoppingRepositoryTests` — Persistence (save/load/delete)
- `MainViewModelTests` — ViewModel logic (add item, mark purchased, clear done)

All tests use **fakes** (e.g., `SynchronousUiDispatcher`) instead of mocks for better maintainability.

## 🛠 Technical Stack

- **Framework:** .NET MAUI 8.0
- **Language:** C# 12
- **UI Pattern:** MVVM (ObservableCollection, INotifyPropertyChanged)
- **Architecture:** Clean Architecture (4 layers + tests)
- **Persistence:** JSON files (future: SQLite with EF Core)
- **Dependency Injection:** Microsoft.Extensions.DependencyInjection
- **Testing:** xUnit + Fakes (no mocking frameworks)

## 📝 Code Highlights

### Clean Architecture Dependency Flow

```csharp
// Domain layer — no dependencies
public class ShoppingItem {
    public string Text { get; set; }
    public bool IsPurchased { get; set; }
}

// Application layer — depends only on Domain
public interface IShoppingRepository {
    Task<List<ShoppingItem>> LoadAsync();
    Task SaveAsync(List<ShoppingItem> items);
}

// Infrastructure layer — implements Application interfaces
public class JsonShoppingRepository : IShoppingRepository { ... }

// Presentation layer — depends on Application
public class MainViewModel {
    private readonly IShoppingRepository _repo;
    public MainViewModel(IShoppingRepository repo) { _repo = repo; }
}

// Mobile layer — wires everything together
builder.Services.AddSingleton<IShoppingRepository, JsonShoppingRepository>();
```

### MVVM Data Binding

```xml
<!-- Zero.Mobile/Views/MainPage.xaml -->
<CollectionView ItemsSource="{Binding Items}">
    <CollectionView.ItemTemplate>
        <DataTemplate>
            <Label Text="{Binding Text}" 
                   TextDecorations="{Binding IsPurchased, Converter={StaticResource PurchasedToStrikethrough}}" />
        </DataTemplate>
    </CollectionView.ItemTemplate>
</CollectionView>
```

## 🎯 Future Enhancements

- [ ] Migrate from JSON to SQLite with EF Core
- [ ] Add categories/tags for items
- [ ] Share lists across devices (Bluetooth/local network)
- [ ] Dark mode theme
- [ ] Barcode scanning for quick item entry

## 📄 License

MIT License - see [LICENSE](LICENSE) for details.

## 🤝 Context

This project was built as a learning exercise in Clean Architecture and MVVM patterns for .NET MAUI. It demonstrates production-quality code organization, testability, and separation of concerns in a mobile app context.

## 📧 Contact

Diogo F. Oliveira — [diogolll@outlook.pt](mailto:diogolll@outlook.pt)

GitHub: [@diogooliveira-math](https://github.com/diogooliveira-math)
