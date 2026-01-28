using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace flappyBird
{
    public class Pipe
    {
        public Rectangle Top { get; set; }
        public Rectangle Bottom { get; set; }
        public double X { get; set; }
        public bool Scored { get; set; }
    }

    public class Raindrop
    {
        public Rectangle Rect { get; set; }
        public double Y { get; set; }
        public double X { get; set; }
        public double Wind { get; set; }
    }

    public partial class MainWindow : Window
    {
        DispatcherTimer timer;
        DispatcherTimer animTimer;

        double birdY = 213;
        double birdVel = 0;
        double gravity = 0.5;
        double jumpPower = -8;
        double jumpPowerOriginal = -8;
        Rectangle birdRect;
        string selectedBirdColor = "bluebird";
        int animFrame = 0;

        List<Pipe> pipes = new List<Pipe>();
        int pipeCounter = 0;

        bool rainEnabled = false;
        bool rainActive = false;
        int rainCounter = 0;
        int rainDuration = 400;
        int rainCooldown = 600;
        List<Raindrop> raindrops = new List<Raindrop>();
        Rectangle rainCloudOverlay;
        double windStrength = 0;

        int score = 0;
        TextBlock scoreText;
        TextBlock gameOverText;
        bool gameOver = false;
        bool gameStarted = false;

        Random rand = new Random();

        public MainWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => Init();

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Space)
                {
                    if (gameOver) Reset();
                    else if (gameStarted) birdVel = jumpPower;
                }
            };
        }

        void Init()
        {
            birdRect = (Rectangle)bird.Children[0];
            menuCanvas.Visibility = Visibility.Visible;

            animFrame = 0;
            UpdateBirdAnimation();
        }

        void SelectBlue(object sender, RoutedEventArgs e)
        {
            selectedBirdColor = "bluebird";
            blueBirdBtn.Background = Brushes.LightGreen;
            redBirdBtn.Background = Brushes.White;
            yellowBirdBtn.Background = Brushes.White;

            animFrame = 0;
            UpdateBirdAnimation();
        }

        void SelectRed(object sender, RoutedEventArgs e)
        {
            selectedBirdColor = "redbird";
            blueBirdBtn.Background = Brushes.White;
            redBirdBtn.Background = Brushes.LightGreen;
            yellowBirdBtn.Background = Brushes.White;

            animFrame = 0;
            UpdateBirdAnimation();
        }

        void SelectYellow(object sender, RoutedEventArgs e)
        {
            selectedBirdColor = "yellowbird";
            blueBirdBtn.Background = Brushes.White;
            redBirdBtn.Background = Brushes.White;
            yellowBirdBtn.Background = Brushes.LightGreen;

            animFrame = 0;
            UpdateBirdAnimation();
        }

        void StartGame(object sender, RoutedEventArgs e)
        {
            rainEnabled = (bool)rainCheckBox.IsChecked;

            rainActive = false;
            rainCounter = 0;
            windStrength = 0;
            raindrops.Clear();
            if (rainCloudOverlay != null)
                rainCloudOverlay.Visibility = Visibility.Hidden;

            menuCanvas.Visibility = Visibility.Hidden;
            gameStarted = true;

            scoreText = new TextBlock
            {
                Text = "Score: 0",
                FontSize = 24,
                Foreground = Brushes.White
            };
            Canvas.SetLeft(scoreText, 10);
            Canvas.SetTop(scoreText, 10);
            Panel.SetZIndex(scoreText, 10);
            background.Children.Add(scoreText);

            gameOverText = new TextBlock
            {
                Text = "GAME OVER\nSpace = Restart",
                FontSize = 32,
                Foreground = Brushes.Red,
                TextAlignment = TextAlignment.Center,
                Visibility = Visibility.Hidden
            };
            Canvas.SetLeft(gameOverText, 200);
            Canvas.SetTop(gameOverText, 150);
            Panel.SetZIndex(gameOverText, 10);
            background.Children.Add(gameOverText);

            rainCloudOverlay = new Rectangle
            {
                Width = 800,
                Height = 512,
                Fill = new SolidColorBrush(Color.FromArgb(0, 100, 100, 100)),
                Visibility = Visibility.Hidden
            };
            Panel.SetZIndex(rainCloudOverlay, 11);
            background.Children.Add(rainCloudOverlay);

            animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            animTimer.Tick += (s, a) => UpdateBirdAnimation();
            animTimer.Start();

            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (s, a) => GameTick();
            timer.Start();

            // ha eső be van kapcsolva, induláskor azonnal esik
            if (rainEnabled)
            {
                rainActive = true;
                rainCounter = 0;
                jumpPower = -5;
                windStrength = (rand.NextDouble() - 0.5) * 4;
                rainCloudOverlay.Visibility = Visibility.Visible;
                rainCloudOverlay.Fill = new SolidColorBrush(Color.FromArgb(80, 50, 50, 50));
                CreateRaindrops();
            }
        }

        void UpdateBirdAnimation()
        {
            if (!gameStarted || gameOver) return;

            animFrame = (animFrame + 1) % 3;
            string[] frames = new string[]
            {
                $"assets/birds/{selectedBirdColor}/{selectedBirdColor}-downflap.png",
                $"assets/birds/{selectedBirdColor}/{selectedBirdColor}-midflap.png",
                $"assets/birds/{selectedBirdColor}/{selectedBirdColor}-upflap.png"
            };

            try
            {
                BitmapImage birdImage = new BitmapImage(new Uri("pack://application:,,,/" + frames[animFrame], UriKind.Absolute));
                birdRect.Fill = new ImageBrush { ImageSource = birdImage };
            }
            catch { }
        }

        void GameTick()
        {
            if (gameOver) return;

            if (rainEnabled)
                HandleRain();

            birdVel += gravity;
            birdY += birdVel;
            Canvas.SetTop(birdRect, birdY);

            if (birdY < 0 || birdY > 421)
            {
                GameEnd();
                return;
            }

            pipeCounter++;
            if (pipeCounter > 90)
            {
                pipeCounter = 0;
                SpawnPipe();
            }

            for (int i = pipes.Count - 1; i >= 0; i--)
            {
                pipes[i].X -= 3;

                Canvas.SetLeft(pipes[i].Top, pipes[i].X);
                Canvas.SetLeft(pipes[i].Bottom, pipes[i].X);

                if (!pipes[i].Scored && pipes[i].X < 84)
                {
                    pipes[i].Scored = true;
                    score++;
                    scoreText.Text = "Score: " + score;
                }

                if (pipes[i].X < -100)
                {
                    background.Children.Remove(pipes[i].Top);
                    background.Children.Remove(pipes[i].Bottom);
                    pipes.RemoveAt(i);
                    continue;
                }

                double topY = Canvas.GetTop(pipes[i].Top);
                double bottomY = Canvas.GetTop(pipes[i].Bottom);

                if (Collide(84, birdY, 34, 24, pipes[i].X, topY, 52, pipes[i].Top.Height) ||
                    Collide(84, birdY, 34, 24, pipes[i].X, bottomY, 52, pipes[i].Bottom.Height))
                {
                    GameEnd();
                    return;
                }
            }
        }

        void HandleRain()
        {
            rainCounter++;

            if (rainActive)
            {
                for (int i = raindrops.Count - 1; i >= 0; i--)
                {
                    raindrops[i].Y += 9;
                    raindrops[i].X += windStrength;

                    Canvas.SetLeft(raindrops[i].Rect, raindrops[i].X);
                    Canvas.SetTop(raindrops[i].Rect, raindrops[i].Y);

                    // ha leesik vagy kimegy, visszarakom felülre
                    if (raindrops[i].Y > 512 || raindrops[i].X < -50 || raindrops[i].X > 850)
                    {
                        raindrops[i].Y = rand.Next(-300, 0);
                        raindrops[i].X = rand.Next(0, 800);
                        Canvas.SetLeft(raindrops[i].Rect, raindrops[i].X);
                        Canvas.SetTop(raindrops[i].Rect, raindrops[i].Y);
                    }
                }

                // ha lejárt az eső időtartama, álljon vissza minden
                if (rainCounter > rainDuration)
                {
                    rainActive = false;
                    rainCounter = 0;
                    jumpPower = jumpPowerOriginal;
                    rainCloudOverlay.Visibility = Visibility.Hidden;

                    // cseppek elrejtve, de megmaradnak, hogy legközelebb újra használjam
                    foreach (var drop in raindrops)
                    {
                        drop.Y = rand.Next(-300, 0);
                        drop.X = rand.Next(0, 800);
                        Canvas.SetLeft(drop.Rect, drop.X);
                        Canvas.SetTop(drop.Rect, drop.Y);
                        drop.Rect.Visibility = Visibility.Hidden;
                    }
                }

                return;
            }

            // ha épp nem esik, csak a cooldown-t mérem, és ha letelt, újra esik
            if (!rainActive && rainEnabled)
            {
                if (rainCounter > rainCooldown)
                {
                    rainActive = true;
                    rainCounter = 0;
                    jumpPower = -5;
                    windStrength = (rand.NextDouble() - 0.5) * 4;
                    rainCloudOverlay.Visibility = Visibility.Visible;
                    rainCloudOverlay.Fill = new SolidColorBrush(Color.FromArgb(80, 50, 50, 50));

                    if (raindrops.Count == 0)
                        CreateRaindrops();
                    else
                    {
                        foreach (var drop in raindrops)
                        {
                            drop.Rect.Visibility = Visibility.Visible;
                        }
                    }
                }
            }
        }

        void CreateRaindrops()
        {
            for (int i = 0; i < 100; i++)
            {
                double randomX = rand.Next(0, 800);

                Rectangle drop = new Rectangle
                {
                    Width = 3,
                    Height = 15,
                    Fill = Brushes.LightBlue,
                    Opacity = 0.85,
                    RenderTransform = new RotateTransform(25)
                };

                Canvas.SetLeft(drop, randomX);
                Canvas.SetTop(drop, rand.Next(-300, 0));
                Panel.SetZIndex(drop, 12);
                background.Children.Add(drop);

                raindrops.Add(new Raindrop
                {
                    Rect = drop,
                    Y = Canvas.GetTop(drop),
                    X = randomX,
                    Wind = (rand.NextDouble() - 0.5) * 2
                });
            }
        }

        void SpawnPipe()
        {
            double gap = 120;
            double gapY = rand.Next(50, 280);

            Rectangle top = new Rectangle
            {
                Width = 52,
                Height = gapY
            };
            Rectangle bottom = new Rectangle
            {
                Width = 52,
                Height = 512 - (gapY + gap)
            };

            BitmapImage pipeImage = new BitmapImage(new Uri("pack://application:,,,/assets/pipe-green.png", UriKind.Absolute));

            top.Fill = new ImageBrush { ImageSource = pipeImage };
            bottom.Fill = new ImageBrush { ImageSource = pipeImage };

            Canvas.SetLeft(top, 800);
            Canvas.SetTop(top, 0);
            Canvas.SetLeft(bottom, 800);
            Canvas.SetTop(bottom, gapY + gap);

            Panel.SetZIndex(top, 2);
            Panel.SetZIndex(bottom, 2);

            background.Children.Add(top);
            background.Children.Add(bottom);

            pipes.Add(new Pipe
            {
                Top = top,
                Bottom = bottom,
                X = 800,
                Scored = false
            });
        }

        bool Collide(double x1, double y1, double w1, double h1,
                     double x2, double y2, double w2, double h2)
        {
            return x1 < x2 + w2 &&
                   x1 + w1 > x2 &&
                   y1 < y2 + h2 &&
                   y1 + h1 > y2;
        }

        void GameEnd()
        {
            gameOver = true;
            gameOverText.Visibility = Visibility.Visible;
            timer.Stop();
            animTimer.Stop();
        }

        void Reset()
        {
            gameOver = false;
            gameStarted = false;
            birdY = 213;
            birdVel = 0;
            score = 0;
            pipeCounter = 0;
            animFrame = 0;
            jumpPower = jumpPowerOriginal;

            rainActive = false;
            rainCounter = 0;
            windStrength = 0;

            // cseppek reset, elrejtve
            foreach (var drop in raindrops)
            {
                drop.Y = rand.Next(-300, 0);
                drop.X = rand.Next(0, 800);
                Canvas.SetLeft(drop.Rect, drop.X);
                Canvas.SetTop(drop.Rect, drop.Y);
                drop.Rect.Visibility = Visibility.Hidden;
            }

            if (rainCloudOverlay != null)
                rainCloudOverlay.Visibility = Visibility.Hidden;

            scoreText.Text = "Score:";
            gameOverText.Visibility = Visibility.Hidden;

            for (int i = pipes.Count - 1; i >= 0; i--)
            {
                background.Children.Remove(pipes[i].Top);
                background.Children.Remove(pipes[i].Bottom);
            }
            pipes.Clear();

            Canvas.SetTop(birdRect, birdY);
            timer?.Stop();
            animTimer?.Stop();

            animFrame = 0;
            UpdateBirdAnimation();

            menuCanvas.Visibility = Visibility.Visible;
        }
    }
}
