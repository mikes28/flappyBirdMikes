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

    public partial class MainWindow : Window
    {
        DispatcherTimer timer;

        // Madár
        double birdY = 213;
        double birdVel = 0;
        const double gravity = 0.5;
        const double jumpPower = -8;
        Rectangle birdRect;

        // Csövek
        List<Pipe> pipes = new List<Pipe>();
        int pipeCounter = 0;

        // Pontszám
        int score = 0;
        TextBlock scoreText;
        TextBlock gameOverText;
        bool gameOver = false;

        Random rand = new Random();

        public MainWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => Start();
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Space)
                {
                    if (gameOver) Reset();
                    else birdVel = jumpPower;
                }
            };
        }

        void Start()
        {
            // Madár referencia
            if (bird.Children.Count > 0)
                birdRect = (Rectangle)bird.Children[0];

            // UI szövegek
            scoreText = new TextBlock { Text = "Score: 0", FontSize = 24, Foreground = Brushes.White };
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

            // Timer
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (s, e) => GameTick();
            timer.Start();
        }

        void GameTick()
        {
            if (gameOver) return;

            // Madár fizika
            birdVel += gravity;
            birdY += birdVel;
            Canvas.SetTop(birdRect, birdY);

            // Határok
            if (birdY < 0 || birdY > 421)
            {
                GameEnd();
                return;
            }

            // Csövek spawn
            pipeCounter++;
            if (pipeCounter > 90)
            {
                pipeCounter = 0;
                SpawnPipe();
            }

            // Csövek frissítése
            for (int i = pipes.Count - 1; i >= 0; i--)
            {
                pipes[i].X -= 3;

                Canvas.SetLeft(pipes[i].Top, pipes[i].X);
                Canvas.SetLeft(pipes[i].Bottom, pipes[i].X);

                // Pont
                if (!pipes[i].Scored && pipes[i].X < 84)
                {
                    pipes[i].Scored = true;
                    score++;
                    scoreText.Text = "Score: " + score;
                }

                // Törlés
                if (pipes[i].X < -100)
                {
                    background.Children.Remove(pipes[i].Top);
                    background.Children.Remove(pipes[i].Bottom);
                    pipes.RemoveAt(i);
                    continue;
                }

                // Ütközés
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

            // Csövek képe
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

        bool Collide(double x1, double y1, double w1, double h1, double x2, double y2, double w2, double h2)
        {
            return x1 < x2 + w2 && x1 + w1 > x2 && y1 < y2 + h2 && y1 + h1 > y2;
        }

        void GameEnd()
        {
            gameOver = true;
            gameOverText.Visibility = Visibility.Visible;
        }

        void Reset()
        {
            gameOver = false;
            birdY = 213;
            birdVel = 0;
            score = 0;
            pipeCounter = 0;
            scoreText.Text = "Score: 0";
            gameOverText.Visibility = Visibility.Hidden;

            for (int i = pipes.Count - 1; i >= 0; i--)
            {
                background.Children.Remove(pipes[i].Top);
                background.Children.Remove(pipes[i].Bottom);
            }
            pipes.Clear();

            Canvas.SetTop(birdRect, birdY);
        }
    }
}
