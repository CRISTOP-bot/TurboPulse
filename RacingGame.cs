using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace TurboPulse
{
    enum GameState { Menu, Playing, GameOver }

    class TrafficCar
    {
        public ModelVisual3D Visual;
        public double X, Z, Speed;
        public double Width = 2.0, Height = 0.8, Depth = 4.0;
    }

    class CoinObj
    {
        public ModelVisual3D Visual;
        public double X, Y, Z;
        public bool Collected;
        public double AnimPhase;
    }

    class PowerUp
    {
        public ModelVisual3D Visual;
        public double X, Y, Z;
        public string Type; // "boost", "shield"
        public bool Collected;
    }

    public partial class RacingGame : Window
    {
        const int SegCount = 45;
        const double SegLen = 14.0;
        const double RoadW = 20.0;
        const double MaxSpeed = 140.0;
        const double Accel = 50.0;
        const double Brake = 70.0;
        const double Friction = 20.0;
        const double SteerBase = 3.8;

        // 3D
        Viewport3D viewport;
        PerspectiveCamera camera;
        Model3DGroup worldGroup;
        ModelVisual3D worldVisual;
        List<ModelVisual3D> segVisuals = new List<ModelVisual3D>();
        List<double> segZ = new List<double>();
        ModelVisual3D playerVisual;
        double playerAngle;

        // Player
        double carX, carSpeed;
        int lives = 3, coinCount = 0;
        double boostTimer, shieldTimer, comboCount, comboTimer;
        const double MaxBoost = 5.0, MaxShield = 8.0;

        // Camera
        double camPosX, camPosY, camPosZ;
        double camLookX, camLookY, camLookZ;
        double camShakeX, camShakeY, camShakeZ;

        // Traffic
        List<TrafficCar> traffic = new List<TrafficCar>();
        double spawnTimer, difficulty = 1.0;

        // Coins
        List<CoinObj> coins = new List<CoinObj>();
        double coinTimer;

        // Power-ups
        List<PowerUp> powerUps = new List<PowerUp>();
        double puTimer;

        // State
        GameState state = GameState.Menu;
        double score, highScore, totalDist, stateTimer;
        Random rnd = new Random();
        bool left, right, up, down;
        DateTime lastFrame;

        // UI
        TextBlock uiScore, uiSpeed, uiCoins, uiLives, uiCombo;
        TextBlock uiBoost, uiShield;
        TextBlock menuTitle, menuStart, menuCredits;
        TextBlock goTitle, goScore, goHigh, goRestart;
        Grid overlayGrid;

        public RacingGame()
        {
            Title = "Turbo Pulse";
            Width = 1200; Height = 800;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Cursor = Cursors.None;
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
            KeyDown += OnKey; KeyUp += OnKeyUp;

            var grid = new Grid(); Content = grid;

            viewport = new Viewport3D(); grid.Children.Add(viewport);
            overlayGrid = new Grid(); grid.Children.Add(overlayGrid);

            SetupScene();
            BuildRoad();
            BuildPlayerCar();
            BuildUI();
            lastFrame = DateTime.Now;

            CompositionTarget.Rendering += GameLoop;
        }

        void SetupScene()
        {
            camera = new PerspectiveCamera
            {
                Position = new Point3D(0, 5, -15),
                LookDirection = new Vector3D(0, -2, 10),
                UpDirection = new Vector3D(0, 1, 0),
                FieldOfView = 65,
                NearPlaneDistance = 0.1,
                FarPlaneDistance = 600
            };
            viewport.Camera = camera;
            camPosX = 0; camPosY = 5; camPosZ = -15;

            worldGroup = new Model3DGroup();
            worldVisual = new ModelVisual3D { Content = worldGroup };
            viewport.Children.Add(worldVisual);

            worldGroup.Children.Add(new AmbientLight(Color.FromRgb(35, 40, 55)));
            worldGroup.Children.Add(new DirectionalLight(
                Color.FromRgb(190, 200, 220), new Vector3D(0.3, -1, -0.6)));

            var skyM = MeshUtils.CreateBox(500, 300, 1);
            var skyMat = new DiffuseMaterial(
                new LinearGradientBrush(Color.FromRgb(15, 20, 50), Color.FromRgb(80, 140, 200), 90));
            var sky = new GeometryModel3D(skyM, skyMat) { BackMaterial = skyMat };
            sky.Transform = new TranslateTransform3D(0, 110, -220);
            worldGroup.Children.Add(sky);

            var sunM = MeshUtils.CreateBox(8, 8, 0.5);
            var sunMat = new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(255, 230, 120)));
            var sun = new GeometryModel3D(sunM, sunMat) { BackMaterial = sunMat };
            sun.Transform = new TranslateTransform3D(50, 70, -190);
            worldGroup.Children.Add(sun);
        }

        void BuildRoad()
        {
            var tr = new Random(42);
            for (int i = 0; i < SegCount; i++)
            {
                var g = new Model3DGroup();

                var roadM = MeshUtils.CreateBox(RoadW, 0.3, SegLen);
                var roadMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(55, 55, 60)));
                g.Children.Add(new GeometryModel3D(roadM, roadMat) { BackMaterial = roadMat });

                double grassW = 22;
                var grasM = MeshUtils.CreateBox(grassW, 0.15, SegLen);
                var grasMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(30, 125, 50)));
                for (int s = -1; s <= 1; s += 2)
                {
                    var gm = new GeometryModel3D(grasM, grasMat) { BackMaterial = grasMat };
                    gm.Transform = new TranslateTransform3D(s * (RoadW / 2 + grassW / 2), -0.08, 0);
                    g.Children.Add(gm);
                }

                double shW = 0.8;
                var shMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(220, 220, 220)));
                for (int s = -1; s <= 1; s += 2)
                {
                    var shM = MeshUtils.CreateBox(shW, 0.2, SegLen);
                    var sm = new GeometryModel3D(shM, shMat) { BackMaterial = shMat };
                    sm.Transform = new TranslateTransform3D(s * (RoadW / 2 + shW / 2), 0, 0);
                    g.Children.Add(sm);
                }

                double railX = RoadW / 2 + 0.6;
                var railMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(190, 170, 90)));
                for (int s = -1; s <= 1; s += 2)
                {
                    var rM = MeshUtils.CreateBox(0.08, 0.35, SegLen);
                    var rm = new GeometryModel3D(rM, railMat) { BackMaterial = railMat };
                    rm.Transform = new TranslateTransform3D(s * railX, 0.18, 0);
                    g.Children.Add(rm);
                    for (int p = 0; p < 3; p++)
                    {
                        var pM = MeshUtils.CreateBox(0.06, 0.5, 0.06);
                        var pm = new GeometryModel3D(pM, railMat) { BackMaterial = railMat };
                        pm.Transform = new TranslateTransform3D(s * railX, 0.25, -SegLen / 2 + 2 + p * 5);
                        g.Children.Add(pm);
                    }
                }

                var cMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 200, 0)));
                var cM = MeshUtils.CreateBox(0.12, 0.04, SegLen - 0.5);
                g.Children.Add(new GeometryModel3D(cM, cMat) { BackMaterial = cMat });

                double lx = -RoadW / 6;
                var lMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 255, 255)));
                for (int lane = 0; lane < 2; lane++)
                {
                    var lM = MeshUtils.CreateBox(0.15, 0.04, 1.8);
                    var lm = new GeometryModel3D(lM, lMat);
                    lm.Transform = new TranslateTransform3D(lx, 0.12, -SegLen / 2 + 1.5 + lane * 5.5);
                    g.Children.Add(lm);
                }

                for (int s = -1; s <= 1; s += 2)
                {
                    if (tr.NextDouble() < 0.45)
                    {
                        double tx = (RoadW / 2 + 4 + tr.NextDouble() * 5) * s;
                        double tz = (tr.NextDouble() - 0.5) * SegLen * 0.6;
                        double ts = 0.6 + tr.NextDouble() * 0.5;

                        var tM = MeshUtils.CreateCylinder(0.18 * ts, 1.0 * ts, 6);
                        var tMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(75, 50, 20)));
                        var trk = new GeometryModel3D(tM, tMat) { BackMaterial = tMat };
                        trk.Transform = new TranslateTransform3D(tx, 0.5 * ts, tz);
                        g.Children.Add(trk);

                        var fM = MeshUtils.CreateCone(0.9 * ts, 1.3 * ts, 8);
                        var fMat = new DiffuseMaterial(new SolidColorBrush(
                            Color.FromRgb(25, (byte)(120 + tr.Next(50)), 35)));
                        var fl = new GeometryModel3D(fM, fMat) { BackMaterial = fMat };
                        fl.Transform = new TranslateTransform3D(tx, 1.3 * ts, tz);
                        g.Children.Add(fl);
                    }
                }

                double zPos = -i * SegLen;
                var vis = new ModelVisual3D { Content = g };
                vis.Transform = new TranslateTransform3D(0, 0, zPos);
                segVisuals.Add(vis); segZ.Add(zPos);
                viewport.Children.Add(vis);
            }
        }

        void BuildPlayerCar()
        {
            var cg = new Model3DGroup();

            var bM = MeshUtils.CreateBox(2.2, 0.55, 4.4);
            var bMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(220, 40, 40)));
            cg.Children.Add(new GeometryModel3D(bM, bMat) { BackMaterial = bMat });

            var cbM = MeshUtils.CreateBox(1.6, 0.4, 2.2);
            var cbMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(50, 60, 80)));
            var cb = new GeometryModel3D(cbM, cbMat) { BackMaterial = cbMat };
            cb.Transform = new TranslateTransform3D(0, 0.7, -0.4);
            cg.Children.Add(cb);

            var gM = MeshUtils.CreateBox(1.4, 0.02, 1.8);
            var gMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(70, 130, 200)));
            var gs = new GeometryModel3D(gM, gMat) { BackMaterial = gMat };
            gs.Transform = new TranslateTransform3D(0, 0.92, -0.4);
            cg.Children.Add(gs);

            double wr = 0.3, ww = 0.35;
            var wMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(15, 15, 15)));
            foreach (var wx in new[] { -1.35, 1.35 })
                foreach (var wz in new[] { -1.6, 1.6 })
                {
                    var wM = MeshUtils.CreateCylinder(wr, ww, 8);
                    var w = new GeometryModel3D(wM, wMat) { BackMaterial = wMat };
                    w.Transform = new TranslateTransform3D(wx, -0.15, wz);
                    cg.Children.Add(w);
                }

            var hM = MeshUtils.CreateBox(0.5, 0.15, 0.1);
            var hMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 230, 160)));
            var hl = new GeometryModel3D(hM, hMat) { BackMaterial = hMat };
            hl.Transform = new TranslateTransform3D(0, 0.15, 2.2);
            cg.Children.Add(hl);

            var taM = MeshUtils.CreateBox(1.0, 0.12, 0.1);
            var taMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 20, 20)));
            var tl = new GeometryModel3D(taM, taMat) { BackMaterial = taMat };
            tl.Transform = new TranslateTransform3D(0, 0.15, -2.2);
            cg.Children.Add(tl);

            var spM = MeshUtils.CreateBox(1.8, 0.04, 0.3);
            var spMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(200, 200, 200)));
            var sp = new GeometryModel3D(spM, spMat) { BackMaterial = spMat };
            sp.Transform = new TranslateTransform3D(0, -0.1, -2.3);
            cg.Children.Add(sp);

            playerVisual = new ModelVisual3D { Content = cg };
            playerVisual.Transform = new TranslateTransform3D(0, 0.25, 0);
            viewport.Children.Add(playerVisual);
        }

        void BuildUI()
        {
            var bg = new Grid();
            overlayGrid.Children.Add(bg);

            uiSpeed = MakeText(36, Color.FromRgb(0, 220, 255), "0 km/h", 20, HorizontalAlignment.Left, VerticalAlignment.Top);
            uiSpeed.Margin = new Thickness(20, 60, 0, 0);
            bg.Children.Add(uiSpeed);

            uiScore = MakeText(22, Color.FromRgb(255, 220, 50), "Score: 0", 20, HorizontalAlignment.Left, VerticalAlignment.Top);
            uiScore.Margin = new Thickness(20, 105, 0, 0);
            bg.Children.Add(uiScore);

            uiCoins = MakeText(22, Color.FromRgb(255, 200, 0), "Coins: 0 +0", 20, HorizontalAlignment.Left, VerticalAlignment.Top);
            uiCoins.Margin = new Thickness(20, 135, 0, 0);
            bg.Children.Add(uiCoins);

            uiLives = MakeText(22, Color.FromRgb(255, 80, 80), "❤❤❤", 20, HorizontalAlignment.Right, VerticalAlignment.Top);
            uiLives.Margin = new Thickness(0, 20, 20, 0);
            bg.Children.Add(uiLives);

            uiCombo = MakeText(18, Color.FromRgb(255, 150, 255), "", 20, HorizontalAlignment.Right, VerticalAlignment.Top);
            uiCombo.Margin = new Thickness(0, 55, 20, 0);
            bg.Children.Add(uiCombo);

            uiBoost = MakeText(16, Color.FromRgb(0, 255, 200), "", 20, HorizontalAlignment.Left, VerticalAlignment.Top);
            uiBoost.Margin = new Thickness(20, 170, 0, 0);
            bg.Children.Add(uiBoost);

            uiShield = MakeText(16, Color.FromRgb(100, 200, 255), "", 20, HorizontalAlignment.Left, VerticalAlignment.Top);
            uiShield.Margin = new Thickness(20, 195, 0, 0);
            bg.Children.Add(uiShield);

            menuTitle = MakeText(72, Color.FromRgb(255, 220, 50), "TURBO PULSE", FontWeights.Bold, HorizontalAlignment.Center, VerticalAlignment.Center);
            menuTitle.Margin = new Thickness(0, -120, 0, 0);
            bg.Children.Add(menuTitle);

            var sub = MakeText(24, Color.FromRgb(150, 200, 255), "3D Racing", FontWeights.Normal, HorizontalAlignment.Center, VerticalAlignment.Center);
            sub.Margin = new Thickness(0, -60, 0, 0);
            bg.Children.Add(sub);

            menuStart = MakeText(28, Color.FromRgb(0, 255, 200), "Press SPACE to Start", FontWeights.Bold, HorizontalAlignment.Center, VerticalAlignment.Center);
            menuStart.Margin = new Thickness(0, 40, 0, 0);
            bg.Children.Add(menuStart);

            menuCredits = MakeText(16, Color.FromRgb(120, 120, 140), "← → Move  |  ↑ Accelerate  |  ↓ Brake  |  Collect coins & avoid traffic", FontWeights.Normal, HorizontalAlignment.Center, VerticalAlignment.Center);
            menuCredits.Margin = new Thickness(0, 90, 0, 0);
            bg.Children.Add(menuCredits);

            goTitle = MakeText(60, Color.FromRgb(255, 50, 50), "GAME OVER", FontWeights.Bold, HorizontalAlignment.Center, VerticalAlignment.Center);
            goTitle.Margin = new Thickness(0, -120, 0, 0);
            goTitle.Visibility = Visibility.Hidden;
            bg.Children.Add(goTitle);

            goScore = MakeText(28, Color.FromRgb(255, 220, 50), "", FontWeights.Bold, HorizontalAlignment.Center, VerticalAlignment.Center);
            goScore.Margin = new Thickness(0, -40, 0, 0);
            goScore.Visibility = Visibility.Hidden;
            bg.Children.Add(goScore);

            goHigh = MakeText(22, Color.FromRgb(200, 200, 200), "", FontWeights.Normal, HorizontalAlignment.Center, VerticalAlignment.Center);
            goHigh.Margin = new Thickness(0, 5, 0, 0);
            goHigh.Visibility = Visibility.Hidden;
            bg.Children.Add(goHigh);

            goRestart = MakeText(26, Color.FromRgb(0, 255, 200), "Press SPACE to Restart", FontWeights.Bold, HorizontalAlignment.Center, VerticalAlignment.Center);
            goRestart.Margin = new Thickness(0, 70, 0, 0);
            goRestart.Visibility = Visibility.Hidden;
            bg.Children.Add(goRestart);
        }

        TextBlock MakeText(double size, Color color, string text, double weight, HorizontalAlignment ha, VerticalAlignment va)
        {
            return new TextBlock
            {
                FontSize = size,
                FontWeight = weight >= 30 ? FontWeights.Bold : FontWeights.Normal,
                Foreground = new SolidColorBrush(color),
                Text = text,
                HorizontalAlignment = ha,
                VerticalAlignment = va,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    Direction = 0,
                    ShadowDepth = 2,
                    Opacity = 0.6,
                    BlurRadius = 4
                }
            };
        }

        TextBlock MakeText(double size, Color color, string text, FontWeight weight, HorizontalAlignment ha, VerticalAlignment va)
        {
            return new TextBlock
            {
                FontSize = size,
                FontWeight = weight,
                Foreground = new SolidColorBrush(color),
                Text = text,
                HorizontalAlignment = ha,
                VerticalAlignment = va,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black, ShadowDepth = 2, Opacity = 0.6, BlurRadius = 4
                }
            };
        }

        void OnKey(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Left) left = true;
            if (e.Key == Key.Right) right = true;
            if (e.Key == Key.Up) up = true;
            if (e.Key == Key.Down) down = true;
            if (e.Key == Key.Space)
            {
                if (state == GameState.Menu) StartGame();
                else if (state == GameState.GameOver) StartGame();
            }
            if (e.Key == Key.Escape) Close();
            if (e.Key == Key.R && state == GameState.GameOver) StartGame();
        }

        void OnKeyUp(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Left) left = false;
            if (e.Key == Key.Right) right = false;
            if (e.Key == Key.Up) up = false;
            if (e.Key == Key.Down) down = false;
        }

        void StartGame()
        {
            state = GameState.Playing;
            carX = 0; carSpeed = 0; score = 0; totalDist = 0;
            lives = 3; coinCount = 0; comboCount = 0; comboTimer = 0;
            boostTimer = 0; shieldTimer = 0; difficulty = 1.0;
            spawnTimer = 0; coinTimer = 0; puTimer = 0; playerAngle = 0;

            foreach (var t in traffic) { viewport.Children.Remove(t.Visual); }
            traffic.Clear();
            foreach (var c in coins) { viewport.Children.Remove(c.Visual); }
            coins.Clear();
            foreach (var p in powerUps) { viewport.Children.Remove(p.Visual); }
            powerUps.Clear();

            menuTitle.Visibility = Visibility.Hidden;
            menuStart.Visibility = Visibility.Hidden;
            menuCredits.Visibility = Visibility.Hidden;
            goTitle.Visibility = Visibility.Hidden;
            goScore.Visibility = Visibility.Hidden;
            goHigh.Visibility = Visibility.Hidden;
            goRestart.Visibility = Visibility.Hidden;

            ShowUI(true);
        }

        void GameOver()
        {
            state = GameState.GameOver;
            if (score > highScore) highScore = score;
            ShowUI(false);

            goTitle.Visibility = Visibility.Visible;
            goScore.Text = $"Score: {(int)score}  |  Coins: {coinCount}";
            goScore.Visibility = Visibility.Visible;
            goHigh.Text = $"Best: {(int)highScore}";
            goHigh.Visibility = Visibility.Visible;
            goRestart.Visibility = Visibility.Visible;
        }

        void ShowUI(bool show)
        {
            var v = show ? Visibility.Visible : Visibility.Hidden;
            uiScore.Visibility = v; uiSpeed.Visibility = v; uiCoins.Visibility = v;
            uiLives.Visibility = v; uiCombo.Visibility = v; uiBoost.Visibility = v;
            uiShield.Visibility = v;
            if (!show)
            { uiBoost.Text = ""; uiShield.Text = ""; uiCombo.Text = ""; }
        }

        void GameLoop(object s, EventArgs e)
        {
            var now = DateTime.Now;
            double delta = (now - lastFrame).TotalSeconds;
            if (delta > 0.05) delta = 0.05;
            dt = delta;
            lastFrame = now;
            stateTimer += dt;

            if (state == GameState.Menu)
            {
                menuStart.Opacity = 0.5 + 0.5 * Math.Sin(stateTimer * 3);
                return;
            }
            if (state == GameState.GameOver) return;

            UpdatePlayer(dt);
            UpdateRoad(dt);
            UpdateTraffic(dt);
            UpdateCoins(dt);
            UpdatePowerUps(dt);
            UpdateCamera(dt);
            UpdateUI();
        }

        void UpdatePlayer(double dt)
        {
            double targetSpeed = 0;
            if (up) targetSpeed = MaxSpeed;
            else if (down) targetSpeed = MaxSpeed * 0.3;
            else targetSpeed = 0;

            if (boostTimer > 0)
            {
                boostTimer -= dt;
                targetSpeed *= 1.5;
                if (boostTimer < 0) boostTimer = 0;
            }

            double accelRate = targetSpeed > carSpeed ? Accel : Friction * 2;
            if (targetSpeed == 0) accelRate = Friction;
            carSpeed += (targetSpeed - carSpeed) * Math.Min(1, accelRate * dt / 20);

            if (carSpeed < 0.1 && targetSpeed == 0) carSpeed = 0;

            double steer = SteerBase * (0.5 + 0.5 * carSpeed / MaxSpeed);
            if (left) carX -= steer * dt;
            if (right) carX += steer * dt;

            double maxX = RoadW / 2 - 1.8;
            carX = Math.Min(Math.Max(carX, -maxX), maxX);

            if (left || right)
                playerAngle += (left ? -1 : 1) * 1.5 * dt * (carSpeed / MaxSpeed);
            else
                playerAngle *= Math.Max(0, 1 - 4 * dt);

            playerAngle = Math.Min(Math.Max(playerAngle, -0.5), 0.5);
            score += carSpeed * dt * 0.3;

            var trans = new Transform3DGroup();
            trans.Children.Add(new RotateTransform3D(
                new AxisAngleRotation3D(new Vector3D(0, 0, 1), playerAngle * 5)));
            trans.Children.Add(new TranslateTransform3D(carX, 0.25, 0));
            playerVisual.Transform = trans;

            
            if (comboTimer > 0) comboTimer -= dt;
            else comboCount = 0;
        }

        void UpdateRoad(double dt)
        {
            double move = carSpeed * dt;
            double minZ = double.MaxValue;
            for (int i = 0; i < SegCount; i++)
            {
                segZ[i] += move;
                if (segZ[i] < minZ) minZ = segZ[i];
            }
            for (int i = 0; i < SegCount; i++)
            {
                if (segZ[i] > SegLen)
                {
                    segZ[i] = minZ - SegLen;
                    minZ = segZ[i];
                }
                ((TranslateTransform3D)segVisuals[i].Transform).OffsetZ = segZ[i];
            }

            foreach (var t in traffic) t.Z += move;
            foreach (var c in coins) if (!c.Collected) c.Z += move;
            foreach (var p in powerUps) if (!p.Collected) p.Z += move;
        }

        double dt;
        void SpawnTraffic()
        {
            double interval = Math.Max(0.2, 0.8 - difficulty * 0.05);
            spawnTimer += dt * carSpeed / 30;
            if (spawnTimer >= interval && carSpeed > 10)
            {
                spawnTimer = 0;
                if (rnd.NextDouble() > 0.45 / difficulty) return;

                var cg = new Model3DGroup();
                bool isTruck = rnd.NextDouble() < 0.25;
                double w = isTruck ? 2.4 : 1.8 + rnd.NextDouble() * 0.4;
                double h = isTruck ? 1.4 : 0.7 + rnd.NextDouble() * 0.2;
                double d = isTruck ? 5.5 : 3.5 + rnd.NextDouble() * 0.8;

                Color col = Color.FromRgb(
                    (byte)rnd.Next(60, 220), (byte)rnd.Next(60, 220), (byte)rnd.Next(60, 220));

                var bM = MeshUtils.CreateBox(w, h, d);
                var bMat = new DiffuseMaterial(new SolidColorBrush(col));
                var body = new GeometryModel3D(bM, bMat) { BackMaterial = bMat };
                body.Transform = new TranslateTransform3D(0, h / 2, 0);
                cg.Children.Add(body);

                if (!isTruck)
                {
                    var cbM = MeshUtils.CreateBox(w * 0.7, h * 0.5, d * 0.45);
                    var cbMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(
                        (byte)(col.R * 0.5), (byte)(col.G * 0.5), (byte)(col.B * 0.5))));
                    var cb = new GeometryModel3D(cbM, cbMat) { BackMaterial = cbMat };
                    cb.Transform = new TranslateTransform3D(0, h + h * 0.25, -d * 0.1);
                    cg.Children.Add(cb);
                }

                double lane = rnd.Next(0, 4);
                double xPos = -RoadW / 2 + 2.5 + lane * (RoadW - 5) / 3;
                xPos = Math.Min(Math.Max(xPos, -RoadW / 2 + w / 2 + 0.5), RoadW / 2 - w / 2 - 0.5);
                double zPos = -(80 + rnd.NextDouble() * 100) - d;

                var vis = new ModelVisual3D { Content = cg };
                vis.Transform = new TranslateTransform3D(xPos, 0, zPos);
                viewport.Children.Add(vis);

                traffic.Add(new TrafficCar
                {
                    Visual = vis, X = xPos, Z = zPos,
                    Speed = 5 + difficulty * 8 + rnd.NextDouble() * 15,
                    Width = w, Height = h, Depth = d
                });
            }
        }

        void UpdateTraffic(double dt)
        {
            SpawnTraffic();
            difficulty = 1.0 + totalDist * 0.00005;
            if (difficulty > 5) difficulty = 5;

            var dead = new List<TrafficCar>();
            foreach (var t in traffic)
            {
                t.Z += t.Speed * dt;
                if (t.Z > 40) { dead.Add(t); continue; }

                double dx = carX - t.X, dz = 0 - t.Z;
                double dist = Math.Sqrt(dx * dx + dz * dz);
                double collideDist = 2.0 + t.Width / 2;
                if (dist < collideDist && Math.Abs(0 - t.Z) < 4.0 + t.Depth / 2)
                {
                    if (shieldTimer > 0)
                    {
                        shieldTimer = 0;
                        uiShield.Text = "";
                        dead.Add(t);
                        score += 50;
                        continue;
                    }
                    HandleCrash();
                    dead.Add(t);
                }
            }
            foreach (var t in dead)
            {
                viewport.Children.Remove(t.Visual);
                traffic.Remove(t);
            }
        }

        void HandleCrash()
        {
            lives--;
            carSpeed *= 0.2;
            camShakeX = 1.0; camShakeY = 0.5;
            if (lives <= 0) { GameOver(); }
        }

        void SpawnCoin()
        {
            coinTimer += dt * carSpeed / 25;
            if (coinTimer >= 1.5 && carSpeed > 5)
            {
                coinTimer = 0;
                if (rnd.NextDouble() > 0.35) return;

                double lane = rnd.Next(0, 4);
                double xPos = -RoadW / 2 + 3 + lane * (RoadW - 6) / 3;
                xPos = Math.Min(Math.Max(xPos, -RoadW / 2 + 1), RoadW / 2 - 1);
                double zPos = -(60 + rnd.NextDouble() * 80);

                var cg = new Model3DGroup();
                var cM = MeshUtils.CreateCylinder(0.3, 0.05, 12);
                var cMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 200, 0)));
                var coin = new GeometryModel3D(cM, cMat) { BackMaterial = cMat };
                coin.Transform = new TranslateTransform3D(0, 0.3, 0);
                cg.Children.Add(coin);

                var cM2 = MeshUtils.CreateCylinder(0.25, 0.04, 12);
                var cMat2 = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 240, 100)));
                var coin2 = new GeometryModel3D(cM2, cMat2) { BackMaterial = cMat2 };
                coin2.Transform = new TranslateTransform3D(0, 0.35, 0);
                cg.Children.Add(coin2);

                var vis = new ModelVisual3D { Content = cg };
                vis.Transform = new TranslateTransform3D(xPos, 0.3, zPos);
                viewport.Children.Add(vis);

                coins.Add(new CoinObj
                {
                    Visual = vis, X = xPos, Y = 0.3, Z = zPos,
                    Collected = false, AnimPhase = rnd.NextDouble() * Math.PI * 2
                });
            }
        }

        void UpdateCoins(double dt)
        {
            SpawnCoin();
            var dead = new List<CoinObj>();
            foreach (var c in coins)
            {
                if (c.Collected || c.Z > 35) { dead.Add(c); continue; }
                c.AnimPhase += dt * 3;

                double dx = carX - c.X, dz = 0 - c.Z;
                double dist = Math.Sqrt(dx * dx + dz * dz);
                if (dist < 2.5 && Math.Abs(0 - c.Z) < 2.5)
                {
                    c.Collected = true;
                    coinCount++;
                    comboCount++;
                    comboTimer = 2.0;
                    double bonus = comboCount > 1 ? comboCount * 5 : 0;
                    score += 10 + bonus;
                    dead.Add(c);
                    continue;
                }

                double bobY = Math.Sin(c.AnimPhase) * 0.15;
                var tg = new Transform3DGroup();
                tg.Children.Add(new RotateTransform3D(
                    new AxisAngleRotation3D(new Vector3D(0, 1, 0), c.AnimPhase * 60)));
                tg.Children.Add(new TranslateTransform3D(c.X, 0.3 + bobY, c.Z));
                c.Visual.Transform = tg;
            }
            foreach (var c in dead)
            {
                viewport.Children.Remove(c.Visual);
                coins.Remove(c);
            }
        }

        void SpawnPowerUp()
        {
            puTimer += dt * carSpeed / 30;
            if (puTimer >= 8.0 && carSpeed > 20)
            {
                puTimer = 0;
                if (rnd.NextDouble() > 0.4) return;

                string type = rnd.NextDouble() < 0.5 ? "boost" : "shield";
                double xPos = (rnd.NextDouble() - 0.5) * (RoadW - 6);
                double zPos = -(60 + rnd.NextDouble() * 60);

                var cg = new Model3DGroup();
                Color col = type == "boost" ? Color.FromRgb(0, 255, 150) : Color.FromRgb(0, 150, 255);

                var bM = MeshUtils.CreateBox(0.6, 0.4, 0.6);
                var bMat = new DiffuseMaterial(new SolidColorBrush(col));
                var box = new GeometryModel3D(bM, bMat) { BackMaterial = bMat };
                box.Transform = new TranslateTransform3D(0, 0.5, 0);
                cg.Children.Add(box);

                var gM = MeshUtils.CreateBox(0.3, 0.02, 0.3);
                var gMat = new EmissiveMaterial(new SolidColorBrush(Color.FromArgb(80, col.R, col.G, col.B)));
                var glow = new GeometryModel3D(gM, gMat) { BackMaterial = gMat };
                glow.Transform = new TranslateTransform3D(0, 0.7, 0);
                cg.Children.Add(glow);

                var vis = new ModelVisual3D { Content = cg };
                vis.Transform = new TranslateTransform3D(xPos, 0.3, zPos);
                viewport.Children.Add(vis);

                powerUps.Add(new PowerUp { Visual = vis, X = xPos, Y = 0.5, Z = zPos, Type = type, Collected = false });
            }
        }

        void UpdatePowerUps(double dt)
        {
            SpawnPowerUp();
            var dead = new List<PowerUp>();
            foreach (var p in powerUps)
            {
                if (p.Collected || p.Z > 35) { dead.Add(p); continue; }

                double dx = carX - p.X, dz = 0 - p.Z;
                double dist = Math.Sqrt(dx * dx + dz * dz);
                if (dist < 2.5 && Math.Abs(0 - p.Z) < 2.5)
                {
                    p.Collected = true;
                    if (p.Type == "boost") { boostTimer = MaxBoost; uiBoost.Text = "BOOST! 🔥"; }
                    else if (p.Type == "shield") { shieldTimer = MaxShield; uiShield.Text = "SHIELD 🛡️"; }
                    score += 25;
                    dead.Add(p);
                    continue;
                }

                double rot = stateTimer * 2;
                var tg = new Transform3DGroup();
                tg.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), rot * 45)));
                tg.Children.Add(new TranslateTransform3D(p.X, 0.3 + Math.Sin(rot * 2) * 0.15, p.Z));
                p.Visual.Transform = tg;
            }
            foreach (var p in dead)
            {
                viewport.Children.Remove(p.Visual);
                powerUps.Remove(p);
            }
        }

        void UpdateCamera(double dt)
        {
            double targetX = carX * 0.4;
            double targetY = 6 + carSpeed * 0.03;
            double targetZ = -12 - carSpeed * 0.04;

            double smooth = 4.0;
            camPosX += (targetX - camPosX + camShakeX) * Math.Min(1, smooth * dt);
            camPosY += (targetY - camPosY + camShakeY) * Math.Min(1, smooth * dt);
            camPosZ += (targetZ - camPosZ + camShakeZ) * Math.Min(1, smooth * dt);

            double lookX = carX * 0.2;
            double lookY = -1.8 - carSpeed * 0.008;
            double lookZ = 10;
            camLookX += (lookX - camLookX + camShakeX * 0.3) * Math.Min(1, smooth * dt);
            camLookY += (lookY - camLookY + camShakeY * 0.3) * Math.Min(1, smooth * dt);
            camLookZ += (lookZ - camLookZ) * Math.Min(1, smooth * dt);

            camera.Position = new Point3D(camPosX, camPosY, camPosZ);
            camera.LookDirection = new Vector3D(camLookX, camLookY, camLookZ);

            camShakeX *= Math.Max(0, 1 - 3 * dt);
            camShakeY *= Math.Max(0, 1 - 3 * dt);
            camShakeZ *= Math.Max(0, 1 - 3 * dt);

            if (shieldTimer > 0)
            {
                shieldTimer -= dt;
                if (shieldTimer <= 0) { shieldTimer = 0; uiShield.Text = ""; }
            }
            if (boostTimer > 0)
            {
                uiBoost.Text = $"BOOST! {(int)boostTimer}s";
            }
            else uiBoost.Text = "";
        }

        void UpdateUI()
        {
            double speedKmh = carSpeed * 2.0;
            uiSpeed.Text = $"{(int)speedKmh} km/h";
            uiScore.Text = $"Score: {(int)score}";
            uiCoins.Text = $"Coins: {coinCount}" + (comboCount > 1 ? $"  x{comboCount}" : "");
            string h = "";
            for (int i = 0; i < lives; i++) h += "\u2665 ";
            for (int i = lives; i < 3; i++) h += "\u2661 ";
            uiLives.Text = h.Trim();

            if (lives == 1) uiLives.Foreground = new SolidColorBrush(Color.FromRgb(255, 50, 50));
            else if (lives == 2) uiLives.Foreground = new SolidColorBrush(Color.FromRgb(255, 200, 50));
            else uiLives.Foreground = new SolidColorBrush(Color.FromRgb(0, 255, 100));

            if (comboCount > 1)
                uiCombo.Text = $"COMBO x{comboCount}!";
            else uiCombo.Text = "";

            totalDist += carSpeed * 0.016;
        }
    }
}
