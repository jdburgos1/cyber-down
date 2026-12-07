# PROJECT_STATE.md — CyberDown (Nombre tentativo)

## 1. Identidad y Visión del Juego
- **Género:** Fútbol americano 2D arcade-táctico (1 jugador vs CPU), perspectiva vertical (atacando de abajo hacia arriba, estilo Madden clásico).
- **Estética:** Pixel art retro-futurista / cyberpunk ligero + estilo cómic (armaduras estilizadas, estelas de neón, retratos expresivos y onomatopeyas visuales como "¡CRACK!", "¡TOUCHDOWN!").
- **Plataformas:** Windows (desarrollo principal) y Android (validado en tablet Samsung Galaxy Tab A8, orientación horizontal).
- **Propiedad Intelectual:** 100% original (equipos, ligas, nombres y escudos ficticios para monetización segura).

## 2. Stack Tecnológico y Arquitectura
- **Motor:** Godot Engine 4 (.NET) — Renderizador: Compatibility.
- **Lenguaje:** C# (.NET 8 SDK) — IDE: Visual Studio Community.
- **Control de Versiones:** Git + GitHub (rama `master`) usando Conventional Commits.
- **Estructura de Carpetas:** `res://src/`, `res://scenes/`, `res://assets/`, `res://data/playbook/`.

## 3. Estado Actual (Completado — 80% del MVP)
- [x] **Módulo 1 (Entorno y QB):** Ventana `1280x720` (`canvas_items`, `expand`), Input Map (`move_up/down/left/right`, `snap_ball`), `Quarterback` (`CharacterBody2D`) con visual centrado (`-14, -14`) y movimiento vectorial (`QuarterbackController.cs`).
- [x] **Módulo 2 (Cancha Vertical, Cámara y Balón):** Cancha `1280x2600` (`Mouse Filter = Ignore`), `Camera2D` independiente en `MatchField` (`Zoom = (0.8, 0.8)`, `Position Smoothing = 5.0`, `Offset.Y = -120`); escena `Football.tscn` (`Z Index = 10`) y `Football.cs` con parábola virtual (`CurrentHeightZ`), bandera `IsKick`, evento `OnBallLanded` y margen de aterrizaje (`0.1s`).
- [x] **Módulo 3 (Receptor y Rutas Ofensivas):** Escena `WideReceiver.tscn` (`CharacterBody2D` + `Area2D` `CatchZone` radio `32`) y `WideReceiverController.cs` (`RunSpeed = 175`, `BallCarrierSpeed = 250`, `MaxCatchHeight = 55`) con navegación por `RouteWaypoints` (con `Clamp` en bordes) y detección de atrapada por señal `AreaEntered`.
- [x] **Módulo 4 (Máquina de Estados de la Jugada):** Controlador `PlayManager.cs` (`PlayState`: `PreSnap`, `Kickoff`, `InPlay`, `BallCaught`, `PlayDead`). Gestiona el `Snap`, transfiere control y objetivo de cámara (`_cameraTarget`) al portador activo (`ActiveBallCarrier`) y auto-alinea tras 2 segundos.
- [x] **Módulo 5 (Defensa Básica y Tacleadas):** Escena `Defender.tscn` (`CharacterBody2D` + `Area2D` `TackleZone` radio `34`, visual `#ff2a55`) y `DefenderController.cs` (`CoverageSpeed = 165`, `PursuitSpeed = 235`) con cobertura individual en `InPlay` y persecución/tacleada exclusiva sobre el `ActiveBallCarrier` en `BallCaught`.
- [x] **Módulo 6 (Motor de Reglas Deportivas en C# Puro):** Clase `GameRulesEngine.cs` (escala `20px = 1 yarda`, zona de anotación rival `Y <= 200`, propia `Y = 2200`) con sistema de 4 *Downs*, `1st & Goal`, *Forward Progress* (`_furthestBallY`), *Out of Bounds* (`X <= 14` o `X >= 1266`), *Touchdown* (+6 pts), conversión PAT (+1/+2 pts), *Field Goal* (+3 pts), *Turnover on Downs*, reloj de 4 cuartos y líneas visuales dinámicas.
- [x] **Módulo 7 (Playbook JSON 3v3 y Equipos Especiales):** `res://data/playbook/plays.json`, `PlayDefinition.cs` y `PlaybookRepository.cs` con 3 jugadas seleccionables; `SpecialTeamsController.cs` y postes dorados (`FieldGoalPosts`) con medidor oscilante de 2 fases y zoom dinámico (`0.55` -> `0.8`).
- [x] **Módulo 8 (HUD Deportivo y Controles Táctiles):** `MatchHUD` (`CanvasLayer`), `HudController.cs` con marcador superior en vivo, banner deportivo, panel táctico Pre-Snap, panel de decisión post-Touchdown (`+1` patada / `+2` conversión), transición automática a Kickoff tras anotar, cambio de cuartos y `TouchControls.cs` (joystick virtual izquierdo + botón animado `SNAP / PATADA`).
- [x] **Módulo 9 (Exportación Android Validada):** Perfil Android (`com.cyberdown.game`, arquitectura `arm64-v8a`, OpenJDK 17 + Android SDK, templates `4.7.2.stable.mono`) compilado a `.apk` y validado a 60 FPS en Samsung Galaxy Tab A8.

## 4. Plan de Módulos (Roadmap)
- [x] M1: Entorno y QB | [x] M2: Cancha, Cámara y Balón | [x] M3: Receptor y Rutas | [x] M4: Máquina de Estados | [x] M5: Defensa Básica | [x] M6: Motor de Reglas | [x] M7: Playbook y Especiales | [x] M8: HUD y Controles Táctiles | [x] M9: Exportación Android
- [ ] M10: Arte final en LibreSprite (sprites 24x32 / 32x32, armaduras neón, onomatopeyas cómic), audio en ChipTone/Audacity y menú principal (`MainMenu.tscn`).

## 5. Próximo Paso Inmediato
- **Módulo 10:** Diseñar los sprites pixel art (`24x32` o `32x32` px) y animaciones en LibreSprite, reemplazar los `ColorRect` provisionales por `AnimatedSprite2D`, añadir viñetas cómic (`¡CRACK!`, `¡TOUCHDOWN!`), efectos de sonido retro y menú principal.