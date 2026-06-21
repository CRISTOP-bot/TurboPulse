# 🏎️ Turbo Pulse - 3D Racing Game

> Un juego de carreras 3D desarrollado en C# con WPF 3D.

![C#](https://img.shields.io/badge/C%23-14.0-239120?style=flat&logo=csharp)
![WPF](https://img.shields.io/badge/WPF-3D-512BD4?style=flat&logo=dotnet)
![Windows](https://img.shields.io/badge/Windows-10|11-0078D6?style=flat&logo=windows)
![License](https://img.shields.io/badge/license-MIT-green?style=flat)

---

## 🎮 Gameplay

- **Flechas**: ← → Mover el coche, ↑ Acelerar, ↓ Frenar
- **R**: Reiniciar después de chocar
- **ESC**: Salir

Esquiva los coches enemigos mientras conduces a máxima velocidad por una carretera infinita con árboles y guardarraíles.

---

## 🚀 Cómo ejecutar

```powershell
.\build.ps1
.\bin\Release\TurboPulse.exe
```

Requiere [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48).

---

## 🧱 Estructura

```
TurboPulse/
├── Program.cs        # Punto de entrada
├── RacingGame.cs     # Lógica del juego, loop 3D, físicas
├── MeshUtils.cs       # Primitivas 3D (cubo, cono, cilindro)
└── build.ps1          # Script de compilación
```

---

## 🖥️ Características

| Característica | Descripción |
|---------------|-------------|
| 🗺️ **Mundo 3D** | Carretera infinita con segmentos que se reciclan |
| 🌲 **Árboles** | Generados proceduralmente en los costados |
| 🚗 **Tráfico** | Coches enemigos con colores aleatorios |
| 🎯 **Colisiones** | Detección y pantalla de Game Over |
| 📊 **HUD** | Velocidad y puntuación en tiempo real |
| 🪄 **Luces** | Iluminación direccional y ambiental 3D |
| 🛣️ **Guardarraíles** | Barreras laterales con postes |

---

## 📦 Descargar

```
git clone https://github.com/CRISTOP-bot/TurboPulse.git
```

---

## 📄 Licencia

MIT © 2026 [CRISTOP-bot](https://github.com/CRISTOP-bot)
