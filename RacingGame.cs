using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace TurboPulse
{
    public class RacingGame : Window
    {
        const int SegCount = 35;
        const double SegLength = 15.0;
        const double RoadW = 18.0;
        const double MaxSpeed = 120.0;
        const double Accel = 40.0;
        const double Brake = 60.0;
        const double Friction = 15.0;
        const double SteerSpeed = 3.5;
        const double SpawnInterval = 0.8;

        Viewport3D viewport;
        PerspectiveCamera camera;
        Model3DGroup worldGroup;
        ModelVisual3D worldVisual;

        List<ModelVisual3D> segVisuals = new List<ModelVisual3D>();
        List<double> segZ = new List<double>();
        ModelVisual3D playerVisual;

        List<ObstacleCar> traffic = new List<ObstacleCar>();

        double carX = 0, speed = 0;
        double score = 0;
        bool gameOver = false;
        double spawnTimer = 0;
        double totalTime = 0;
        Random rnd = new Random();
        bool left, right, up, down;

        FrameworkElement hud;
        TextBlock scoreText, speedText, gameOverText;

        public RacingGame()
        {
            Title = "Turbo Pulse";
            Width = 1200; Height = 800;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Cursor = Cursors.None;
            KeyDown += OnKey;
            KeyUp += OnKeyUp;

            var grid = new Grid();
            Content = grid;

            viewport = new Viewport3D();
            grid.Children.Add(viewport);

            SetupScene();
            BuildRoad();
            BuildPlayerCar();
            BuildHUD(grid);

            CompositionTarget.Rendering += GameLoop;
        }

        void SetupScene()
        {
            camera = new PerspectiveCamera
            {
                Position = new Point3D(0, 8, 22),
                LookDirection = new Vector3D(0, -1.5, -10),
                UpDirection = new Vector3D(0, 1, 0),
                FieldOfView = 60,
                NearPlaneDistance = 0.1,
                FarPlaneDistance = 500
            };
            viewport.Camera = camera;

            worldGroup = new Model3DGroup();
            worldVisual = new ModelVisual3D { Content = worldGroup };
            viewport.Children.Add(worldVisual);

            worldGroup.Children.Add(new AmbientLight(Color.FromRgb(40, 45, 60)));
            worldGroup.Children.Add(new DirectionalLight(
                Color.FromRgb(200, 210, 230), new Vector3D(0.3, -1, -0.5)));

            var skyMesh = MeshUtils.CreateBox(400, 250, 1);
            var skyMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(25, 35, 70)));
            var skyModel = new GeometryModel3D(skyMesh, skyMat) { BackMaterial = skyMat };
            skyModel.Transform = new TranslateTransform3D(0, 90, -180);
            worldGroup.Children.Add(skyModel);

            var sunMesh = MeshUtils.CreateBox(6, 6, 0.2);
            var sunMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 220, 100)));
            var sunModel = new GeometryModel3D(sunMesh, sunMat) { BackMaterial = sunMat };
            sunModel.Transform = new TranslateTransform3D(40, 55, -170);
            worldGroup.Children.Add(sunModel);
        }

        void BuildRoad()
        {
            var treeRnd = new Random(42);
            for (int i = 0; i < SegCount; i++)
            {
                var group = new Model3DGroup();

                var roadMesh = MeshUtils.CreateBox(RoadW, 0.3, SegLength);
                var roadMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(60, 60, 65)));
                var roadModel = new GeometryModel3D(roadMesh, roadMat) { BackMaterial = roadMat };
                group.Children.Add(roadModel);

                double grassW = 20;
                var grassMesh = MeshUtils.CreateBox(grassW, 0.15, SegLength);
                var grassMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(35, 130, 55)));
                var grassModel = new GeometryModel3D(grassMesh, grassMat) { BackMaterial = grassMat };
                grassModel.Transform = new TranslateTransform3D(RoadW / 2 + grassW / 2, -0.08, 0);
                group.Children.Add(grassModel);
                var grassModel2 = new GeometryModel3D(grassMesh, grassMat) { BackMaterial = grassMat };
                grassModel2.Transform = new TranslateTransform3D(-(RoadW / 2 + grassW / 2), -0.08, 0);
                group.Children.Add(grassModel2);

                double shoulderW = 1.0;
                for (int side = -1; side <= 1; side += 2)
                {
                    var shMesh = MeshUtils.CreateBox(shoulderW, 0.25, SegLength);
                    var shMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(220, 220, 220)));
                    var shModel = new GeometryModel3D(shMesh, shMat) { BackMaterial = shMat };
                    shModel.Transform = new TranslateTransform3D(side * (RoadW / 2 + shoulderW / 2), 0, 0);
                    group.Children.Add(shModel);
                }

                double railW = 0.1, railH = 0.4;
                double railX = RoadW / 2 + 0.8;
                for (int side = -1; side <= 1; side += 2)
                {
                    var railMesh = MeshUtils.CreateBox(railW, railH, SegLength);
                    var railMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(200, 180, 100)));
                    var railModel = new GeometryModel3D(railMesh, railMat) { BackMaterial = railMat };
                    railModel.Transform = new TranslateTransform3D(side * railX, 0.2, 0);
                    group.Children.Add(railModel);

                    double postH = 0.55;
                    for (int p = 0; p < 3; p++)
                    {
                        var postMesh = MeshUtils.CreateBox(0.08, postH, 0.08);
                        var postMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(160, 140, 80)));
                        var post = new GeometryModel3D(postMesh, postMat) { BackMaterial = postMat };
                        post.Transform = new TranslateTransform3D(side * railX, postH / 2, -SegLength / 2 + 2 + p * 5.5);
                        group.Children.Add(post);
                    }
                }

                double laneX = -RoadW / 6;
                for (int lane = 0; lane < 2; lane++)
                {
                    var markMesh = MeshUtils.CreateBox(0.2, 0.05, 1.8);
                    var markMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 255, 255)));
                    var markModel = new GeometryModel3D(markMesh, markMat);
                    markModel.Transform = new TranslateTransform3D(laneX, 0.15, -SegLength / 2 + 1.5 + lane * 5.5);
                    group.Children.Add(markModel);
                }

                var centerMesh = MeshUtils.CreateBox(0.15, 0.05, SegLength - 0.5);
                var centerMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 200, 0)));
                var centerModel = new GeometryModel3D(centerMesh, centerMat) { BackMaterial = centerMat };
                group.Children.Add(centerModel);

                for (int side = -1; side <= 1; side += 2)
                {
                    if (treeRnd.NextDouble() < 0.5)
                    {
                        double tx = (RoadW / 2 + 4 + treeRnd.NextDouble() * 5) * side;
                        double tz = (treeRnd.NextDouble() - 0.5) * SegLength * 0.7;
                        double ts = 0.7 + treeRnd.NextDouble() * 0.5;

                        var trunkM = MeshUtils.CreateCylinder(0.2 * ts, 1.2 * ts, 6);
                        var trunkMat2 = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(80, 55, 25)));
                        var trunk = new GeometryModel3D(trunkM, trunkMat2) { BackMaterial = trunkMat2 };
                        trunk.Transform = new TranslateTransform3D(tx, 0.6 * ts, tz);
                        group.Children.Add(trunk);

                        var foliageM = MeshUtils.CreateCone(1.0 * ts, 1.5 * ts, 8);
                        var folMat = new DiffuseMaterial(new SolidColorBrush(
                            Color.FromRgb(25, (byte)(130 + treeRnd.Next(50)), 35)));
                        var foliage = new GeometryModel3D(foliageM, folMat) { BackMaterial = folMat };
                        foliage.Transform = new TranslateTransform3D(tx, 1.6 * ts, tz);
                        group.Children.Add(foliage);
                    }
                }

                double zPos = i * SegLength;
                var visual = new ModelVisual3D { Content = group };
                visual.Transform = new TranslateTransform3D(0, 0, -zPos);

                segVisuals.Add(visual);
                segZ.Add(-zPos);
                viewport.Children.Add(visual);
            }
        }

        void BuildPlayerCar()
        {
            var carGroup = new Model3DGroup();

            var bodyMesh = MeshUtils.CreateBox(2.2, 0.6, 4.2);
            var bodyMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(220, 50, 50)));
            var body = new GeometryModel3D(bodyMesh, bodyMat) { BackMaterial = bodyMat };
            body.Transform = new TranslateTransform3D(0, 0.3, 0);
            carGroup.Children.Add(body);

            var cabinMesh = MeshUtils.CreateBox(1.6, 0.45, 2.0);
            var cabinMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(60, 70, 90)));
            var cabin = new GeometryModel3D(cabinMesh, cabinMat) { BackMaterial = cabinMat };
            cabin.Transform = new TranslateTransform3D(0, 0.75, -0.3);
            carGroup.Children.Add(cabin);

            var glassMesh = MeshUtils.CreateBox(1.4, 0.02, 1.6);
            var glassMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(80, 140, 200)));
            var glass = new GeometryModel3D(glassMesh, glassMat) { BackMaterial = glassMat };
            glass.Transform = new TranslateTransform3D(0, 0.98, -0.3);
            carGroup.Children.Add(glass);

            double wheelW = 0.3, wheelR = 0.35;
            double[] wheelXs = { -1.3, 1.3 };
            double[] wheelZs = { -1.5, 1.5 };
            foreach (var wx in wheelXs)
                foreach (var wz in wheelZs)
                {
                    var wMesh = MeshUtils.CreateCylinder(wheelR, wheelW, 8);
                    var wMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(20, 20, 20)));
                    var wheel = new GeometryModel3D(wMesh, wMat) { BackMaterial = wMat };
                    wheel.Transform = new TranslateTransform3D(wx, -0.1, wz);
                    carGroup.Children.Add(wheel);
                }

            var headMesh = MeshUtils.CreateBox(0.4, 0.2, 0.1);
            var headMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 220, 150)));
            var headLight = new GeometryModel3D(headMesh, headMat) { BackMaterial = headMat };
            headLight.Transform = new TranslateTransform3D(0, 0.2, 2.1);
            carGroup.Children.Add(headLight);

            var tailMesh = MeshUtils.CreateBox(0.8, 0.15, 0.1);
            var tailMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(255, 0, 0)));
            var tailLights = new GeometryModel3D(tailMesh, tailMat) { BackMaterial = tailMat };
            tailLights.Transform = new TranslateTransform3D(0, 0.2, -2.1);
            carGroup.Children.Add(tailLights);

            playerVisual = new ModelVisual3D();
            playerVisual.Content = carGroup;
            playerVisual.Transform = new TranslateTransform3D(0, 0.3, 18);
            viewport.Children.Add(playerVisual);
        }

        void BuildHUD(Grid grid)
        {
            var stack = new StackPanel
            {
                Margin = new Thickness(20),
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Left
            };

            scoreText = new TextBlock
            {
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(255, 220, 50)),
                Text = "Score: 0"
            };

            speedText = new TextBlock
            {
                FontSize = 40,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0, 220, 255)),
                Text = "0 km/h",
                Margin = new Thickness(0, 5, 0, 0)
            };

            gameOverText = new TextBlock
            {
                FontSize = 60,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(255, 50, 50)),
                Text = "GAME OVER",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Hidden
            };

            var restartText = new TextBlock
            {
                FontSize = 20,
                Foreground = new SolidColorBrush(Color.FromRgb(200, 200, 200)),
                Text = "Press R to restart",
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 80, 0, 0),
                Visibility = Visibility.Hidden
            };
            restartText.Name = "restartText";

            var centerPanel = new Grid();
            centerPanel.Children.Add(gameOverText);
            centerPanel.Children.Add(restartText);

            stack.Children.Add(scoreText);
            stack.Children.Add(speedText);
            grid.Children.Add(stack);
            grid.Children.Add(centerPanel);

            hud = stack;
        }

        void OnKey(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Left) left = true;
            if (e.Key == Key.Right) right = true;
            if (e.Key == Key.Up) up = true;
            if (e.Key == Key.Down) down = true;
            if (e.Key == Key.R && gameOver) Restart();
            if (e.Key == Key.Space && gameOver) Restart();
            if (e.Key == Key.Escape) Close();
        }

        void OnKeyUp(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Left) left = false;
            if (e.Key == Key.Right) right = false;
            if (e.Key == Key.Up) up = false;
            if (e.Key == Key.Down) down = false;
        }

        void Restart()
        {
            carX = 0; speed = 0; score = 0; totalTime = 0;
            traffic.Clear(); gameOver = false;
            gameOverText.Visibility = Visibility.Hidden;
            var parent = gameOverText.Parent as Grid;
            if (parent != null)
            {
                foreach (var child in parent.Children)
                {
                    if (child is TextBlock tb && tb.Name == "restartText")
                        tb.Visibility = Visibility.Hidden;
                }
            }
            spawnTimer = 0;
        }

        void GameLoop(object s, EventArgs e)
        {
            if (gameOver) return;

            var now = DateTime.Now;
            double dt = (now - lastFrame).TotalSeconds;
            if (dt > 0.05) dt = 0.05;
            lastFrame = now;
            totalTime += dt;

            UpdatePlayer(dt);
            UpdateRoad(dt);
            UpdateTraffic(dt);
            UpdateCamera();
            UpdateHUD();
        }

        DateTime lastFrame = DateTime.Now;

        void UpdatePlayer(double dt)
        {
            if (up) speed = Math.Min(speed + Accel * dt, MaxSpeed);
            else if (down) speed = Math.Max(speed - Brake * dt, 0);
            else speed = Math.Max(0, speed - Friction * dt);

            if (left) carX -= SteerSpeed * dt * (1 + speed / MaxSpeed);
            if (right) carX += SteerSpeed * dt * (1 + speed / MaxSpeed);

            double maxX = RoadW / 2 - 1.5;
            carX = Math.Min(Math.Max(carX, -maxX), maxX);

            score += speed * dt * 0.5;

            playerVisual.Transform = new TranslateTransform3D(carX, 0.3, 18);
        }

        void UpdateRoad(double dt)
        {
            double move = speed * dt;
            double minZ = double.MaxValue;
            for (int i = 0; i < SegCount; i++)
            {
                segZ[i] += move;
                if (segZ[i] < minZ) minZ = segZ[i];
            }

            double recycleThreshold = SegLength;
            for (int i = 0; i < SegCount; i++)
            {
                if (segZ[i] > recycleThreshold)
                {
                    segZ[i] = minZ - SegLength;
                    minZ = segZ[i];
                }
                ((TranslateTransform3D)segVisuals[i].Transform).OffsetZ = segZ[i];
            }

            foreach (var t in traffic)
            {
                t.Z += move;
            }
        }

        void SpawnObstacle()
        {
            var group = new Model3DGroup();

            double h = 0.8, w = 2.0, d = 4.0;
            var bodyMesh = MeshUtils.CreateBox(w, h, d);
            Color color = Color.FromRgb(
                (byte)rnd.Next(80, 220), (byte)rnd.Next(80, 220), (byte)rnd.Next(80, 220));
            var bodyMat = new DiffuseMaterial(new SolidColorBrush(color));
            var body = new GeometryModel3D(bodyMesh, bodyMat) { BackMaterial = bodyMat };
            body.Transform = new TranslateTransform3D(0, 0.4, 0);
            group.Children.Add(body);

            var cabinMesh = MeshUtils.CreateBox(w * 0.7, h * 0.6, d * 0.5);
            var cabinMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(
                (byte)(color.R * 0.6), (byte)(color.G * 0.6), (byte)(color.B * 0.6))));
            var cabin = new GeometryModel3D(cabinMesh, cabinMat) { BackMaterial = cabinMat };
            cabin.Transform = new TranslateTransform3D(0, 0.9, -0.3);
            group.Children.Add(cabin);

            double xPos = (rnd.NextDouble() - 0.5) * (RoadW - 4);
            xPos = Math.Min(Math.Max(xPos, -RoadW / 2 + 2), RoadW / 2 - 2);
            double zPos = -(80 + rnd.NextDouble() * 120);

            var visual = new ModelVisual3D { Content = group };
            visual.Transform = new TranslateTransform3D(xPos, 0.3, zPos);
            viewport.Children.Add(visual);

            traffic.Add(new ObstacleCar
            {
                Visual = visual,
                X = xPos,
                Z = zPos,
                Speed = 5 + speed * 0.3 + rnd.NextDouble() * 10
            });
        }

        void UpdateTraffic(double dt)
        {
            spawnTimer += dt * speed / 20;
            if (spawnTimer >= SpawnInterval && speed > 5)
            {
                spawnTimer = 0;
                if (rnd.NextDouble() < 0.5)
                    SpawnObstacle();
            }

            var dead = new List<ObstacleCar>();
            foreach (var t in traffic)
            {
                t.Z += t.Speed * dt;
                if (t.Z > 40)
                {
                    dead.Add(t);
                    continue;
                }

                double hx = carX, hz = 18;
                double dx = hx - t.X, dz = hz - t.Z;
                double dist = Math.Sqrt(dx * dx + dz * dz);
                if (dist < 2.5 && Math.Abs(hz - t.Z) < 4.5)
                {
                    Crash();
                }
            }

            foreach (var t in dead)
            {
                viewport.Children.Remove(t.Visual);
                traffic.Remove(t);
            }
        }

        void Crash()
        {
            gameOver = true;
            gameOverText.Visibility = Visibility.Visible;
            var parent = gameOverText.Parent as Grid;
            if (parent != null)
            {
                foreach (var child in parent.Children)
                {
                    if (child is TextBlock tb && tb.Name == "restartText")
                        tb.Visibility = Visibility.Visible;
                }
            }
        }

        void UpdateCamera()
        {
            double camZ = 22 - speed * 0.05;
            double camY = 8 + speed * 0.02;
            camera.Position = new Point3D(carX * 0.3, camY, camZ);
            camera.LookDirection = new Vector3D(-carX * 0.1, -1.5 - speed * 0.01, -10);
        }

        void UpdateHUD()
        {
            scoreText.Text = $"Score: {(int)score}";
            speedText.Text = $"{(int)(speed * 1.5)} km/h";
        }

        class ObstacleCar
        {
            public ModelVisual3D Visual;
            public double X, Z, Speed;
        }
    }
}
