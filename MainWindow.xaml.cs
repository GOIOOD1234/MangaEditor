
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CefSharp;
using CefSharp.Wpf;
using ImageMagick;
using LiteDB;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using WpfApp2.Properties.PublishProfiles;
using WpfApp2.Windows;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Threading;
using CefSharp;
using LibVLCSharp.Shared;
using Microsoft.Win32;
using CefSharp;
using CefSharp.Wpf;
using System.Windows.Input;
namespace WpfApp2
{
    public partial class MainWindow : Window
    {
        private DatabaseManager<Manga> dbManager;
        private string selectionDB;
        private string selectionTable;
        private const string myPath = "DatabasesManga";
        public ObservableCollection<BitmapImage> Images { get; set; } = new ObservableCollection<BitmapImage>();
        //public DatabaseManager<Manga> DbManager { get => dbManager; set => dbManager = value; }
        private List<string> selectedImageFiles = new List<string>();

        private Manga selectManga;
        private int count = 0;
        private bool saveImagr = false;
        private List<TextBlock> mangaTextBlocks = new List<TextBlock>();
        private TextBlock currentSelectedTextBlock;
        private System.Windows.Point mousePosition;
        private System.Windows.Point _lastMousePosition;
        private bool _isDragging = false;
        private System.Windows.Point _lastMousePosition2;
        private bool _isDragging2;
        private const string saveMessage = "not found chapter";
        public static string MyPath => myPath;
        private LibVLC _libVLC;
        private LibVLCSharp.Shared.MediaPlayer _mediaPlayer;
        private Media _media;
        private string _currentFilePath;
        private DispatcherTimer _timer;
        private bool _isDraggingSlider = false;
        private DispatcherTimer subtitleTimer;
        private bool pleyVoide = true;

        public MainWindow()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            InitializeComponent();
            CreateDatabaseDirectory();
            LoadDatabasesAndCollections();
            windowsTab();
            this.PreviewKeyDown += Window_KeyDown;
            InitializeComponent();
            InitializeCefSharp();
            Core.Initialize();

            _libVLC = new LibVLC();

            EditChapterReversoBrowser.Address = Settings1.Default.WEBVLS;

            _mediaPlayer = new LibVLCSharp.Shared.MediaPlayer(_libVLC);


            VideoView.Visibility = Visibility.Collapsed;
            VideoView.MediaPlayer = _mediaPlayer;

            // חיבור Thumb של Slider לאירועי DragStarted/DragCompleted
            PositionSlider.ApplyTemplate();
            if (PositionSlider.Template.FindName("PART_Track", PositionSlider) is Track track)
            {
                track.Thumb.DragStarted += Thumb_DragStarted;
                track.Thumb.DragCompleted += Thumb_DragCompleted;
            }

            // טיימר לעדכון Slider
            _timer = new DispatcherTimer();
            _timer.Interval = System.TimeSpan.FromMilliseconds(200);
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }



        private void Window_KeyUp(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.D)
            {
                if (currentSelectedTextBlock != null)
                {
                    DuplicateTextBlock(currentSelectedTextBlock);
                    e.Handled = true; // כדי למנוע פעולה ברירת מחדל של המערכת
                }
            }

        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.FocusedElement != EditChapterReversoBrowser)
            {
                switch (e.Key)
                {
                    case Key.Left:
                        SeekBackward();
                        e.Handled = true;
                        break;
                    case Key.Right:
                        SeekForward();
                        e.Handled = true;
                        break;
                    case Key.Up:
                        VolumeUp();
                        e.Handled = true;
                        break;
                    case Key.Down:
                        VolumeDown();
                        e.Handled = true;
                        break;
                    case Key.Escape:
                        ToggleFullScreen();
                        e.Handled = true;
                        break;
                    case Key.F1:
                        flipViode();
                        e.Handled = true;
                        break;

                }
            }
            if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
            {
                if (e.Key == Key.I)
                {
                    if (saveImagr)
                    {
                        SaveImage();
                    }
                    e.Handled = true;
                }
                else if (e.Key == Key.S)
                {
                    // הפעלת הפונקציה שלך
                    if (saveImagr)
                    {
                        bool sava = savaData();
                        if (sava)
                        {
                            messageEdit.Content = "Update successfully";
                        }
                        else
                        {
                            messageEdit.Content = "not Update successfully";
                        }
                    }

                    e.Handled = true;
                }


            }
            if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control)
            {
                UndoLastLine();
            }
            if (e.Key == Key.Y && Keyboard.Modifiers == ModifierKeys.Control)
            {
                RedoLastLine();
            }

            double moveAmount = 20; // מספר פיקסלים להזזה בכל לחיצה

            switch (e.Key)
            {
                case Key.Left:
                    ImageTranslate.X += moveAmount;
                    break;
                case Key.Right:
                    ImageTranslate.X -= moveAmount;
                    break;
                case Key.Up:
                    ImageTranslate.Y += moveAmount;
                    break;
                case Key.Down:
                    ImageTranslate.Y -= moveAmount;
                    break;
            }
            if (ImageManga != null && saveImagr)
            {
                // הגבלת התזוזה כדי לא לצאת מגבולות התמונה
                double scaledImageWidth = ImageManga.Source.Width * ImageScale.ScaleX;
                double scaledImageHeight = ImageManga.Source.Height * ImageScale.ScaleY;

                double viewportWidth = MangaScrollViewer.ActualWidth;
                double viewportHeight = MangaScrollViewer.ActualHeight;

                if (scaledImageWidth > viewportWidth)
                {
                    double minX = viewportWidth - scaledImageWidth;
                    double maxX = 0;
                    ImageTranslate.X = Math.Max(minX, Math.Min(maxX, ImageTranslate.X));
                }
                else
                {
                    ImageTranslate.X = (viewportWidth - scaledImageWidth) / 2;
                }

                if (scaledImageHeight > viewportHeight)
                {
                    double minY = viewportHeight - scaledImageHeight;
                    double maxY = 0;
                    ImageTranslate.Y = Math.Max(minY, Math.Min(maxY, ImageTranslate.Y));
                }
                else
                {
                    ImageTranslate.Y = (viewportHeight - scaledImageHeight) / 2;
                }
            }


        }

        public void flipViode()
        {
            if(_mediaPlayer != null)
            {
                if (_mediaPlayer.Play())
                {
                    _mediaPlayer.Pause();
                }
                else if (!_mediaPlayer.Play())
                {
                    _mediaPlayer.Play();
                }
            }
          
      }
        


        private void CreateDatabaseDirectory()
        {
            string dbDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MyPath);
            if (!Directory.Exists(dbDirectory))
            {
                Directory.CreateDirectory(dbDirectory);
            }
        }

        private void windowsTab()
        {
            if (!string.IsNullOrEmpty(selectionDB) && !string.IsNullOrEmpty(selectionTable))
            {
                addChapter.Visibility = Visibility.Visible;
                LsChapter.Visibility = Visibility.Visible;

            }
            else
            {
                addChapter.Visibility = Visibility.Collapsed;
                LsChapter.Visibility = Visibility.Collapsed;
                Edit.Visibility = Visibility.Collapsed;
                delectButton.Visibility = Visibility.Collapsed;

                Import.Visibility = Visibility.Collapsed;
                delectButton.Visibility = Visibility.Collapsed;
                

            }
        }

        private void LoadDatabasesAndCollections()
        {

            ListProject.ItemsSource = getAllDB();
            ImagesListView.ItemsSource = Images;
        }



        private List<DatabaseInfo> getAllDB()
        {
            string folderPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MyPath);

            if (!Directory.Exists(folderPath))
            {
                return new List<DatabaseInfo>();
            }

            var dbFiles = Directory.GetFiles(folderPath, "*.db");

            var dbInfos = new List<DatabaseInfo>();

            foreach (var filePath in dbFiles)
            {
                try
                {
                    using var db = new LiteDatabase(filePath);
                    var collections = db.GetCollectionNames();

                    foreach (var collectionName in collections)
                    {
                        dbInfos.Add(new DatabaseInfo
                        {
                            DatabaseName = System.IO.Path.GetFileName(filePath),
                            Collections = new List<string> { collectionName }
                        });
                    }

                }
                catch (Exception ex)
                {
                    MessagesProject.Content = "error in getDB";
                }
            }
            return dbInfos;
        }

        private void CreatProject(object sender, RoutedEventArgs e)
        {
            string dbName = NameProject.Text.Trim();
            string collectionName = "A" + getAllDB().Count.ToString();

            if (string.IsNullOrWhiteSpace(dbName))
            {
                MessagesProject.Content = "Please enter a valid database name.";
                return;
            }

            string dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MyPath, dbName + ".db");

            if (File.Exists(dbPath))
            {
                dbManager.Dispose();
                MessagesProject.Content = $"Project '{dbName}' already exists. Please choose a different name.";
                return;
            }

            // עוטף את יצירת מסד הנתונים וסגירתו בבלוק try-catch כדי לטפל בשגיאות.
            try
            {
                // וודא שהחיבור הקודם סגור לפני יצירת חיבור חדש.
                dbManager?.Dispose();

                // יצירת מופע חדש של DatabaseManager.
                dbManager = new DatabaseManager<Manga>();

                // יצירת מסד הנתונים בפועל.
                dbManager.CreateDatabase(dbPath, collectionName);

                MessagesProject.Content = $"Project Name '{dbName}' created successfully.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + collectionName);
                MessagesProject.Content = $"Error creating project: {ex.Message}";
            }
            finally
            {
                if (dbManager != null)
                {
                    dbManager.Dispose();
                }

                LoadDatabasesAndCollections();
            }
        }

        private void ListProject_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListProject.SelectedItem is DatabaseInfo selected)
            {
                if (selected != null)
                {
                    selectionDB = selected.DatabaseName;
                    selectionTable = selected.Collections[0];

                    // 1. סגור כל חיבור ישן לפני פתיחת חדש
                    dbManager?.Dispose();

                    // 2. בנה את הנתיב המלא ופתח את מסד הנתונים
                    dbManager = new DatabaseManager<Manga>();
                    string fullDbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MyPath, selectionDB);
                    dbManager.OpenDatabase(fullDbPath, selectionTable);

                    MessagesProject.Content = "selected Progect name: \n" + selected.DatabaseName + "count of " + selected.Collections.Count.ToString();
                    windowsTab();

                    // 3. קרא ל-getMangas כדי לטעון את הנתונים מהחיבור הפתוח
                    ListChapter.ItemsSource = getMangas();
                    Edit.Visibility = Visibility.Collapsed;
                    delectButton.Visibility = Visibility.Collapsed;
                    Import.Visibility = Visibility.Collapsed;
                }
            }
        }

        public List<Manga> getMangas()
        {
            // ודא שהחיבור קיים ופעיל
            if (dbManager != null)
            {
                try
                {
                    return dbManager.GetAll();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error retrieving chapters: {ex.Message}");
                    return new List<Manga>();
                }
            }
            return new List<Manga>();
        }


        private void UploadImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.webp";
            ofd.Multiselect = true;
            if (ofd.ShowDialog() == true)
            {
                // נקה בחירות קודמות כדי למנוע כפילויות בהעלאות מרובות
                selectedImageFiles.Clear();
                Images.Clear();

                foreach (var file in ofd.FileNames)
                {
                    // יצירת BitmapImage להצגה
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(file);
                    bitmap.EndInit();
                    Images.Add(bitmap);

                    // שמירת הנתיב של הקובץ שנבחר
                    selectedImageFiles.Add(file);
                }
            }
        }

        private void SavaCreatManga(object sender, RoutedEventArgs e)
        {
            // Check if a project is selected
            if (string.IsNullOrEmpty(selectionDB) || string.IsNullOrEmpty(selectionTable) || dbManager == null)
            {
                MessagesEdit.Content = "Please select a project first.";
                return;
            }

          


            try
            {
                // 1. Check for a chapter name
                if (!string.IsNullOrEmpty(chapter.Text))
                {
                    // 2. Check if images were selected
                    if (selectedImageFiles.Count > 0)
                    {
                        var collection = dbManager.GetCollection();
                        // בדיקה אם כבר קיים פרק עם אותו שם
                        bool chapterExists = collection.FindOne(x => x.chapter == chapter.Text) != null;
                        if (chapterExists)
                        {
                            MessagesEdit.Content = "Chapter with this name already exists. Please choose a different name.";
                            return;
                        }
                        int countCollection = collection.Count();
                        if (countCollection < 0)
                        {
                            countCollection = 0;
                        }

                        // 3. Create the image directory ONLY if images exist
                        string projectDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MyPath, System.IO.Path.GetFileNameWithoutExtension(selectionDB));
                        string mangaImagesDirectory = System.IO.Path.Combine(projectDirectory, "MangaImages", chapter.Text + "_chapter" + (countCollection + 1).ToString());

                        if (Directory.Exists(mangaImagesDirectory))
                        {
                            MessagesEdit.Content = "Chapter with this name already exists. Please choose a different name.";
                            return;
                        }

                        Directory.CreateDirectory(mangaImagesDirectory);

                        List<string> savedImagePaths = new List<string>();
                        int countItams = 0;

                        // 4. Loop through the images and save them
                        foreach (var originalFilePath in selectedImageFiles)
                        {
                            string fileName = $"page_{countItams:D3}{System.IO.Path.GetExtension(originalFilePath)}";
                            string destinationPath = System.IO.Path.Combine(mangaImagesDirectory, fileName);
                            File.Copy(originalFilePath, destinationPath);
                            savedImagePaths.Add(destinationPath);
                            countItams++;
                        }

                        // 5. Insert the new Manga object into the database
                        Manga manga = new Manga
                        {
                            chapter = chapter.Text,
                            ImagesPath = savedImagePaths,
                            Texts = Enumerable.Repeat(string.Empty, savedImagePaths.Count).ToList(),
                            id = Guid.NewGuid().ToString()
                        };

                        collection.Insert(manga);
                        selectManga = manga;
                        MessagesEdit.Content = "Creat Chapter completed successfully";
                        NumImag.Content = "count image: " + savedImagePaths.Count.ToString();
                        ListChapter.ItemsSource = getMangas();
                    }
                    else
                    {
                        MessagesEdit.Content = "Creat Chapter uncompleted successfully because there are no Images.";
                    }
                }
                else
                {
                    MessagesEdit.Content = "Please enter a chapter name.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                MessagesEdit.Content = "Income failed";
            }
        }

        private void NextImageButton_Click(object sender, RoutedEventArgs e)
        {

            if (count < selectManga.ImagesPath.Count - 1)
            {
                count++;
                setImageManga();
            }
        }

        private void previousImageButton_Click(object sender, RoutedEventArgs e)
        {
            if (count > 0)
            {
                count--;
                setImageManga();
            }
        }

        private void ListChapter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListChapter.SelectedItem is Manga selected)
            {
                if (selected != null && !selected.chapter.Equals(saveMessage))
                {
                    if (selected.ImagesPath != null && selected.ImagesPath.Count > 0)
                    {
                        delectButton.Visibility = Visibility.Visible;
                        selectManga = selected;
                        delectButton.Content = "delete" +selectManga.chapter;
                        setImageManga();
                        Edit.Visibility = Visibility.Visible;

                        Import.Visibility = Visibility.Visible;
                        updeatEdit();
                    }

                }
            }
        }

        private void DeleteSelectChapter_Click(object sender, RoutedEventArgs e)
        {
            if (Edit.Visibility == Visibility.Visible && selectManga != null)
            {
                try
                {
                    // 1. מחיקת התמונות מהדיסק
                    foreach (var imagePath in selectManga.ImagesPath)
                    {
                        if (File.Exists(imagePath))
                            File.Delete(imagePath);
                    }

                    // 2. מחיקת התיקייה של הפרק
                    string projectDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MyPath, System.IO.Path.GetFileNameWithoutExtension(selectionDB));
                    string mangaImagesDirectory = System.IO.Path.Combine(projectDirectory, "MangaImages", selectManga.chapter + "_chapter" + (dbManager.GetCollection().Count() + 1)); // זה צריך להתאים למספר התיקיה הנוכחית

                    // אם רוצים להיות בטוחים, אפשר לבדוק את כל התיקיות שמתחילות בשם הפרק
                    var directories = Directory.GetDirectories(System.IO.Path.Combine(projectDirectory, "MangaImages"), selectManga.chapter + "_chapter*");
                    foreach (var dir in directories)
                    {
                        Directory.Delete(dir, true); // true = למחוק גם תוכן
                    }

                    // 3. מחיקה מה-DB לפי אובייקט
                    if (dbManager != null)
                    {
                        bool deleted = dbManager.DeleteItemByObject(selectManga);
                        if (!deleted)
                        {
                            MessageBox.Show("Error: could not delete the manga from the database.");
                            return;
                        }
                    }

                    // 4. ניקוי תצוגה ועדכון רשימה
                    Images.Clear();
                    selectManga = null;
                    Edit.Visibility = Visibility.Collapsed;
                    Import.Visibility = Visibility.Collapsed;

                    // 5. ריענון רשימת הפרקים
                    ListChapter.ItemsSource = null;
                    ListChapter.ItemsSource = getMangas();

                    MessagesEdit.Content = "Chapter deleted successfully.";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"שגיאה במחיקת פרק: {ex.Message}");
                }
            }
        }







        public void updeatEdit()
        {
            //דף עריכה
            FontSize.Text = Settings1.Default.SizeFontEdit.ToString();
            FontSizeBrush.Text = Settings1.Default.SizeBrushEdit.ToString();
            LabelSize.Content = "Font Size: " + Settings1.Default.SizeFontEdit;
            LabelSizeBrush.Content = "Brush Size: " + Settings1.Default.SizeBrushEdit;
            string defaultFont = Settings1.Default.FontEdit;
            FontFamilyPicker.SelectedItem = new System.Windows.Media.FontFamily(defaultFont);
            SelectNameFont.SelectedItem = new System.Windows.Media.FontFamily(defaultFont);
            Translation.FontSize = Settings1.Default.BubbleSize;

            var drawColor = Settings1.Default.ColorMangaScrollViewer;
            var mediaColor = System.Windows.Media.Color.FromArgb(drawColor.A, drawColor.R, drawColor.G, drawColor.B);



            //דף הגדרות
            var saved = Settings1.Default.ColorMangaScrollViewer;
            SavaColorMangaScrollViewer.SelectedColor = System.Windows.Media.Color.FromArgb(saved.A, saved.R, saved.G, saved.B);

            MangaScrollViewer.Background = new SolidColorBrush(SavaColorMangaScrollViewer.SelectedColor.Value);
            Note.FontSize = Settings1.Default.NoteSIze;
            FontSizeSave.Text = Settings1.Default.SizeFontEdit.ToString();
            BrushSizeSave.Text = Settings1.Default.SizeBrushEdit.ToString();
            SizeNote.Text = Settings1.Default.NoteSIze.ToString();
            SizeBubble.Text = Settings1.Default.BubbleSize.ToString();
            //פונקציות
            bool viweTranslate = Settings1.Default.viewTranslationWAB;
            if (viweTranslate)
            {
                InitializeCefSharp();
                if (ReversoBrowser.Visibility == Visibility.Collapsed)
                {
                    // הקוד שלך כאן, למשל:
                    ReversoBrowser.Visibility = Visibility.Visible;
                    ((Grid)ReversoBrowser.Parent).RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
                    ((Grid)ReversoBrowser.Parent).RowDefinitions[1].Height = new GridLength(5); // GridSplitte
                }


            }
            else
            {
                ReversoBrowser.Visibility = Visibility.Collapsed;
                ((Grid)ReversoBrowser.Parent).RowDefinitions[0].Height = new GridLength(0);
                ((Grid)ReversoBrowser.Parent).RowDefinitions[1].Height = new GridLength(0); // מסתיר גם את ה-Splitter
            }
        }




        public void setImageManga()
        {
            ImageCanvas.Children.Clear();
            ImageCanvas.Children.Add(ImageManga);
            Note.Text = selectManga.Texts[count];

            string imagePath = selectManga.ImagesPath[count];
            //cuttentPath.Content = imagePath;
            // 🟢 קורא את הקובץ לבייטים כדי לוודא שלא יישאר נעול
            byte[] imageBytes = File.ReadAllBytes(imagePath);
            using (var ms = new MemoryStream(imageBytes))
            {
                BitmapImage bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = ms;   // טוען מהזיכרון, לא ישירות מהקובץ
                bmp.EndInit();
                bmp.Freeze();
                ImageManga.Source = bmp;
                InitializeDrawingBitmap(bmp);
            }

            PageEdit.Content = "Page: " + count.ToString();
            messageEdit.Content = "";
            FitImageToScrollViewer();
        }


        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LsChapter.IsSelected)
            {
                ListChapter.ItemsSource = getMangas();
            }
            if (Edit.IsSelected)
            {
                saveImagr = true;
            }
            else
            {
                saveImagr = false;
            }

        }

        public bool savaData()
        {
            try
            {
                // 1. בדיקה שה-dbManager כבר נוצר ופעיל
                if (dbManager == null || string.IsNullOrEmpty(selectionDB) || string.IsNullOrEmpty(selectionTable))
                {
                    MessageBox.Show("Database connection is not open.");
                    return false;
                }

                // 2. עדכן את האובייקט בזיכרון
                selectManga.Texts[count] = Note.Text;

                // 3. קח את האובייקט המעודכן ועדכן אותו במסד הנתונים
                var collection = dbManager.GetCollection();
                bool updated = collection.Update(selectManga);

                // 4. בצע בדיקה מפורטת
                if (updated)
                {

                    return true;
                }
                else
                {
                    // זה קורה אם ה-ID לא קיים

                    return false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred: " + ex.Message);
                return false;
            }
        }


        private void SaveTranslator_Click(object sender, RoutedEventArgs e)
        {
            bool sava = savaData();
            if (sava)
            {
                messageEdit.Content = "Update successfully";
            }
            else
            {
                messageEdit.Content = "not Update successfully";
            }

        }

      

        private void AddTextButton_Click(object sender, RoutedEventArgs e)
        {
            // וודא שיש טקסט בתיבת התרגום
            if (string.IsNullOrWhiteSpace(Translation.Text))
            {
                MessageBox.Show("Please enter text in the 'Translation' box before adding it.", "No Text", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedColor = ColorPickerControl.SelectedColor ?? System.Windows.Media.Colors.White;
            double fontSize = 12;
            if (double.TryParse(FontSize.Text, out double parsedSize))
            {
                fontSize = parsedSize;
            }

            FontFamily fontToUse = new FontFamily("Arial");
            if (FontFamilyPicker.SelectedItem is FontFamily selectedFont)
            {
                fontToUse = selectedFont;
            }

            var newTextBlock = new TextBlock
            {
                Text = Translation.Text,
                FontSize = fontSize,

                Foreground = new SolidColorBrush(selectedColor),
                FontFamily = fontToUse,
                Padding = new Thickness(5),
                IsHitTestVisible = true,
                FlowDirection = Translation.FlowDirection
            };

            // הגדרת Context Menu חדש עבור כל TextBlock שנוצר
            var contextMenu = new ContextMenu();

            // יצירת MenuItem למחיקה
            var deleteMenuItem = new MenuItem();
            deleteMenuItem.Header = "delete";
            deleteMenuItem.Click += (s, ev) =>
            {
                // מחיקת ה-TextBlock מה-Canvas ומהרשימה
                ImageCanvas.Children.Remove(newTextBlock);
                mangaTextBlocks.Remove(newTextBlock);
            };

            // יצירת MenuItem לעריכה
            var editMenuItem = new MenuItem();
            editMenuItem.Header = "editing txt";
            editMenuItem.Click += (s, ev) =>
            {
                // קריאה לפונקציה שתפתח חלון לעריכה
                EditTextBlockContent(newTextBlock);
            };

            contextMenu.Items.Add(deleteMenuItem);
            contextMenu.Items.Add(editMenuItem);

            newTextBlock.ContextMenu = contextMenu;

            // הגדרת מאפיינים נוספים כמו גרירה
            newTextBlock.MouseLeftButtonDown += TextBlock_MouseLeftButtonDown;
            newTextBlock.MouseMove += TextBlock_MouseMove;
            newTextBlock.MouseLeftButtonUp += TextBlock_MouseLeftButtonUp;

            // הוספת יכולת סיבוב עם כפתור ימני של העכבר
            newTextBlock.MouseRightButtonDown += TextBlock_MouseRightButtonDown;
            newTextBlock.MouseMove += TextBlock_Rotate_MouseMove;
            newTextBlock.MouseRightButtonUp += TextBlock_MouseRightButtonUp;


            // הוספת ה־TextBlock ל־Canvas
            Canvas.SetZIndex(newTextBlock, 2);
            ImageCanvas.Children.Add(newTextBlock);
            mangaTextBlocks.Add(newTextBlock);
        }
        private void TextBlock_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var textBlock = (TextBlock)sender;
            currentSelectedTextBlock = textBlock;
            _isDragging2 = true;
            _lastMousePosition2 = e.GetPosition(ImageCanvas);
            textBlock.CaptureMouse();
            e.Handled = true; // כדי למנוע את פתיחת ה-ContextMenu
        }

        private void EditTextBlockContent(System.Windows.Controls.TextBlock textBlockToEdit)
        {
            var editWindow = new System.Windows.Window
            {
                Title = "Text Editing",
                Width = 450,
                Height = 500,
                WindowStartupLocation = System.Windows.WindowStartupLocation.CenterScreen,
                Background = System.Windows.Media.Brushes.Black,
                Foreground = System.Windows.Media.Brushes.White
            };

            var stackPanel = new System.Windows.Controls.StackPanel { Margin = new System.Windows.Thickness(10) };

            // תיבת טקסט לעריכת התוכן
            var textBox = new System.Windows.Controls.TextBox
            {
                Text = textBlockToEdit.Text,
                Margin = new System.Windows.Thickness(0, 0, 0, 10),
                Width = 400,
                Height = 150,
                FontSize = 16,
                AcceptsReturn = true,
                TextWrapping = System.Windows.TextWrapping.Wrap,
                Background = System.Windows.Media.Brushes.Black,
                FlowDirection = System.Windows.FlowDirection.RightToLeft,
                Foreground = System.Windows.Media.Brushes.White
            };

            // תיבת טקסט לעריכת גודל פונט
            var fontSizeBox = new System.Windows.Controls.TextBox
            {
                Text = textBlockToEdit.FontSize.ToString(),
                Margin = new System.Windows.Thickness(0, 0, 0, 10),
                Width = 100,
                Height = 25,
                Background = System.Windows.Media.Brushes.Black,
                Foreground = System.Windows.Media.Brushes.White
            };

            // תיבת טקסט לעריכת זווית הסיבוב
            var rotationAngleBox = new System.Windows.Controls.TextBox
            {
                Text = (textBlockToEdit.RenderTransform is System.Windows.Media.RotateTransform rotate) ? rotate.Angle.ToString() : "0",
                Margin = new System.Windows.Thickness(0, 0, 0, 10),
                Width = 100,
                Height = 25,
                Background = System.Windows.Media.Brushes.Black,
                Foreground = System.Windows.Media.Brushes.White
            };

            // DropShadowEffect קיים (אם יש)
            var existingShadowEffect = textBlockToEdit.Effect as System.Windows.Media.Effects.DropShadowEffect;

            // תיבת טקסט לגודל הצללית
            var shadowSizeBox = new System.Windows.Controls.TextBox
            {
                Text = existingShadowEffect != null ? existingShadowEffect.BlurRadius.ToString() : "5",
                Margin = new System.Windows.Thickness(0, 0, 0, 10),
                Width = 100,
                Height = 25,
                Background = System.Windows.Media.Brushes.Black,
                Foreground = System.Windows.Media.Brushes.White
            };

            // תיבת טקסט לעומק הצללית
            var shadowDepthBox = new System.Windows.Controls.TextBox
            {
                Text = existingShadowEffect != null ? existingShadowEffect.ShadowDepth.ToString() : "4",
                Margin = new System.Windows.Thickness(0, 0, 0, 10),
                Width = 100,
                Height = 25,
                Background = System.Windows.Media.Brushes.Black,
                Foreground = System.Windows.Media.Brushes.White
            };

            // תיבת סימון לצללית
            var enableShadowCheckBox = new System.Windows.Controls.CheckBox
            {
                Content = "Enable Shadow",
                IsChecked = existingShadowEffect != null,
                Foreground = System.Windows.Media.Brushes.White,
                Margin = new System.Windows.Thickness(0, 0, 0, 10)
            };

            // ComboBox עם כל הפונטים
            var fontPicker = new System.Windows.Controls.ComboBox
            {
                ItemsSource = System.Windows.Media.Fonts.SystemFontFamilies,
                SelectedItem = textBlockToEdit.FontFamily,
                Width = 200,
                Height = 30,
                Foreground = System.Windows.Media.Brushes.Black
            };
            fontPicker.ItemTemplate = new System.Windows.DataTemplate(typeof(System.Windows.Media.FontFamily))
            {
                VisualTree = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.TextBlock))
            };
            fontPicker.ItemTemplate.VisualTree.SetBinding(System.Windows.Controls.TextBlock.TextProperty, new System.Windows.Data.Binding("Source"));
            fontPicker.ItemTemplate.VisualTree.SetBinding(System.Windows.Controls.TextBlock.FontFamilyProperty, new System.Windows.Data.Binding("."));
            fontPicker.ItemTemplate.VisualTree.SetValue(System.Windows.Controls.TextBlock.FontSizeProperty, 14.0);

            // תיבות סימון לעיצוב טקסט
            var boldCheckBox = new System.Windows.Controls.CheckBox { Content = "Bold", Foreground = System.Windows.Media.Brushes.White };
            var italicCheckBox = new System.Windows.Controls.CheckBox { Content = "Italic", Foreground = System.Windows.Media.Brushes.White };
            var underlineCheckBox = new System.Windows.Controls.CheckBox { Content = "Underline", Foreground = System.Windows.Media.Brushes.White };
            var strikeoutCheckBox = new System.Windows.Controls.CheckBox { Content = "Strikeout", Foreground = System.Windows.Media.Brushes.White };

            var formattingPanel = new System.Windows.Controls.StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new System.Windows.Thickness(0, 0, 0, 10) };
            formattingPanel.Children.Add(boldCheckBox);
            formattingPanel.Children.Add(italicCheckBox);
            formattingPanel.Children.Add(underlineCheckBox);
            formattingPanel.Children.Add(strikeoutCheckBox);

            // פקדי בחירת צבע
            var primaryColorPicker = new Xceed.Wpf.Toolkit.ColorPicker
            {
                SelectedColor = (textBlockToEdit.Foreground as System.Windows.Media.SolidColorBrush)?.Color ?? System.Windows.Media.Colors.White,
                Width = 150,
                Margin = new System.Windows.Thickness(0, 0, 0, 10)
            };
            var outlineColorPicker = new Xceed.Wpf.Toolkit.ColorPicker
            {
                SelectedColor = System.Windows.Media.Colors.Black,
                Width = 150,
                Margin = new System.Windows.Thickness(0, 0, 0, 10)
            };
            var shadowColorPicker = new Xceed.Wpf.Toolkit.ColorPicker
            {
                SelectedColor = existingShadowEffect?.Color ?? System.Windows.Media.Colors.Black,
                Width = 150,
                Margin = new System.Windows.Thickness(0, 0, 0, 10)
            };

            // כפתורים
            var saveButton = new System.Windows.Controls.Button
            {
                Content = "Save changes",
                Width = 120,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            };
            var closeButton = new System.Windows.Controls.Button
            {
                Content = "Close",
                Width = 120,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Margin = new System.Windows.Thickness(0, 5, 0, 0)
            };

            // לחצן שמירה
            saveButton.Click += (s, e) =>
            {
                textBlockToEdit.Text = textBox.Text;

                if (double.TryParse(fontSizeBox.Text, out double newSize))
                {
                    textBlockToEdit.FontSize = newSize;
                }

                if (fontPicker.SelectedItem is System.Windows.Media.FontFamily newFont)
                {
                    textBlockToEdit.FontFamily = newFont;
                }

                if (double.TryParse(rotationAngleBox.Text, out double newAngle))
                {
                    var rotateTransform = textBlockToEdit.RenderTransform as System.Windows.Media.RotateTransform;
                    if (rotateTransform == null)
                    {
                        rotateTransform = new System.Windows.Media.RotateTransform();
                        textBlockToEdit.RenderTransform = rotateTransform;
                        textBlockToEdit.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
                    }
                    rotateTransform.Angle = newAngle;
                }

                textBlockToEdit.Foreground = new System.Windows.Media.SolidColorBrush(
                    primaryColorPicker.SelectedColor.GetValueOrDefault(System.Windows.Media.Colors.White)
                );

                // עדכון צללית רק אם Enable Shadow מסומן
                if (enableShadowCheckBox.IsChecked == true &&
                    double.TryParse(shadowSizeBox.Text, out double newShadowSize) &&
                    double.TryParse(shadowDepthBox.Text, out double newShadowDepth))
                {
                    var dropShadowEffect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        Color = shadowColorPicker.SelectedColor.GetValueOrDefault(System.Windows.Media.Colors.Black),
                        Direction = 315,
                        BlurRadius = newShadowSize,
                        Opacity = 1,
                        ShadowDepth = newShadowDepth
                    };
                    textBlockToEdit.Effect = dropShadowEffect;
                }
                else
                {
                    textBlockToEdit.Effect = null; // אין צללית
                }

                textBlockToEdit.TextDecorations.Clear();
                textBlockToEdit.FontWeight = (boldCheckBox.IsChecked == true) ? System.Windows.FontWeights.Bold : System.Windows.FontWeights.Normal;
                textBlockToEdit.FontStyle = (italicCheckBox.IsChecked == true) ? System.Windows.FontStyles.Italic : System.Windows.FontStyles.Normal;
                if (underlineCheckBox.IsChecked == true) textBlockToEdit.TextDecorations.Add(System.Windows.TextDecorations.Underline);
                if (strikeoutCheckBox.IsChecked == true) textBlockToEdit.TextDecorations.Add(System.Windows.TextDecorations.Strikethrough);

                editWindow.Close();
            };

            closeButton.Click += (s, e) => editWindow.Close();

            // הוספת רכיבים ל־StackPanel
            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Type new text:", FontWeight = System.Windows.FontWeights.Bold });
            stackPanel.Children.Add(textBox);

            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Font Size:", FontWeight = System.Windows.FontWeights.Bold });
            stackPanel.Children.Add(fontSizeBox);

            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Rotation Angle (in degrees):", FontWeight = System.Windows.FontWeights.Bold });
            stackPanel.Children.Add(rotationAngleBox);

            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Font Family:", FontWeight = System.Windows.FontWeights.Bold });
            stackPanel.Children.Add(fontPicker);

            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Formatting:", FontWeight = System.Windows.FontWeights.Bold });
            stackPanel.Children.Add(formattingPanel);

            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Colors:", FontWeight = System.Windows.FontWeights.Bold });
            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Primary:", Margin = new System.Windows.Thickness(5, 0, 0, 0) });
            stackPanel.Children.Add(primaryColorPicker);
            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Outline (simulated with shadow):", Margin = new System.Windows.Thickness(5, 0, 0, 0) });
            stackPanel.Children.Add(outlineColorPicker);
            stackPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Shadow:", FontWeight = System.Windows.FontWeights.Bold, Margin = new System.Windows.Thickness(5, 0, 0, 0) });
            stackPanel.Children.Add(shadowColorPicker);

            var shadowSettingsPanel = new System.Windows.Controls.StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new System.Windows.Thickness(0, 0, 0, 10) };
            shadowSettingsPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Size:", Margin = new System.Windows.Thickness(5, 0, 5, 0) });
            shadowSettingsPanel.Children.Add(shadowSizeBox);
            shadowSettingsPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Depth:", Margin = new System.Windows.Thickness(15, 0, 5, 0) });
            shadowSettingsPanel.Children.Add(shadowDepthBox);
            stackPanel.Children.Add(shadowSettingsPanel);

            // הוספת CheckBox לצללית
            stackPanel.Children.Add(enableShadowCheckBox);

            stackPanel.Children.Add(saveButton);
            stackPanel.Children.Add(closeButton);

            // עטיפה ב־ScrollViewer
            var scrollViewer = new System.Windows.Controls.ScrollViewer
            {
                VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Disabled,
                Content = stackPanel
            };

            editWindow.Content = scrollViewer;
            editWindow.ShowDialog();

            messagesEdit.Content = "Text successfully changed";
        }




        private void TextBlock_Rotate_MouseMove(object sender, MouseEventArgs e)
        {
            if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
            {
                if (currentSelectedTextBlock != null && _isDragging2)
                {
                    System.Windows.Point newPosition = e.GetPosition(ImageCanvas);
                    System.Windows.Point textBlockCenter = new System.Windows.Point(
                        System.Windows.Controls.Canvas.GetLeft(currentSelectedTextBlock) + currentSelectedTextBlock.ActualWidth / 2,
                        System.Windows.Controls.Canvas.GetTop(currentSelectedTextBlock) + currentSelectedTextBlock.ActualHeight / 2
                    );

                    System.Windows.Vector oldVector = new System.Windows.Vector(_lastMousePosition2.X - textBlockCenter.X, _lastMousePosition2.Y - textBlockCenter.Y);
                    System.Windows.Vector newVector = new System.Windows.Vector(newPosition.X - textBlockCenter.X, newPosition.Y - textBlockCenter.Y);

                    double angle = System.Windows.Vector.AngleBetween(oldVector, newVector);

                    // עדכון זווית הסיבוב
                    RotateTransform rotateTransform = currentSelectedTextBlock.RenderTransform as RotateTransform;
                    if (rotateTransform == null)
                    {
                        rotateTransform = new RotateTransform();
                        currentSelectedTextBlock.RenderTransform = rotateTransform;
                        currentSelectedTextBlock.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
                    }

                    rotateTransform.Angle += angle;
                    _lastMousePosition2 = newPosition;
                }
            }
        }

        private void TextBlock_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (currentSelectedTextBlock != null)
            {
                currentSelectedTextBlock.ReleaseMouseCapture();
                _isDragging2 = false;
                currentSelectedTextBlock = null;
            }
        }
        private void DuplicateTextBlock(TextBlock original)
        {
            // יצירת עותק חדש של ה-TextBlock עם אותם מאפייני טקסט ועיצוב
            var copy = new TextBlock
            {
                Text = original.Text,
                FontSize = original.FontSize,
                Foreground = original.Foreground,
                FontFamily = original.FontFamily,
                Padding = original.Padding,
                FlowDirection = Translation.FlowDirection,
                IsHitTestVisible = true // מאפשר אינטראקציה עם העותק החדש
            };

            // העתקת המיקום של ה-TextBlock המקורי והוספת היסט קטן
            // כדי שהעותק יופיע מעט הצידה ובולט יותר
            double left = Canvas.GetLeft(original);
            double top = Canvas.GetTop(original);
            Canvas.SetLeft(copy, left + 10); // מזיז 10 פיקסלים ימינה
            Canvas.SetTop(copy, top + 10);   // מזיז 10 פיקסלים למטה

            // שכפול ההגדרות של ContextMenu (תפריט לחיצה ימנית)
            var contextMenu = new ContextMenu();

            // יצירת פריט "delete" עבור ה-ContextMenu של העותק
            var deleteMenuItem = new MenuItem { Header = "delete" };
            deleteMenuItem.Click += (s, ev) =>
            {
                // מחיקת העותק מה-Canvas ומהרשימה הפנימית (mangaTextBlocks)
                ImageCanvas.Children.Remove(copy);
                mangaTextBlocks.Remove(copy);
            };

            // יצירת פריט "edit text" עבור ה-ContextMenu של העותק
            var editMenuItem = new MenuItem { Header = "edit text" };
            editMenuItem.Click += (s, ev) => EditTextBlockContent(copy); // פותח חלון עריכה עבור העותק

            // הוספת הפריטים לתפריט
            contextMenu.Items.Add(deleteMenuItem);
            contextMenu.Items.Add(editMenuItem);

            // הגדרת ה-ContextMenu עבור העותק
            copy.ContextMenu = contextMenu;

            // שכפול ה-RenderTransform (לדוגמה, סיבוב)
            // ה-Clone() מבטיח אובייקט טרנספורמציה חדש ולא הפניה לאותו אובייקט
            copy.RenderTransform = original.RenderTransform?.Clone();
            // שכפול נקודת הייחוס לטרנספורמציה (לרוב מרכז האלמנט)
            copy.RenderTransformOrigin = original.RenderTransformOrigin;

            // צירוף אירועי עכבר לגרירת הטקסט על התמונה
            copy.MouseLeftButtonDown += TextBlock_MouseLeftButtonDown;
            copy.MouseMove += TextBlock_MouseMove;
            copy.MouseLeftButtonUp += TextBlock_MouseLeftButtonUp;

            // צירוף אירועי עכבר לסיבוב הטקסט עם כפתור ימני ולחיצת Shift
            copy.MouseRightButtonDown += TextBlock_MouseRightButtonDown;
            copy.MouseMove += TextBlock_Rotate_MouseMove;
            copy.MouseRightButtonUp += TextBlock_MouseRightButtonUp;

            // הוספת העותק החדש ל-Canvas והגדרת ZIndex
            Canvas.SetZIndex(copy, 2); // וודא שהטקסט מופיע מעל התמונה
            ImageCanvas.Children.Add(copy);
            mangaTextBlocks.Add(copy); // הוספת העותק לרשימה הפנימית למעקב
        }



        // פונקציה לגרירת הטקסט על התמונה
        private void TextBlock_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var textBlock = (TextBlock)sender;
            currentSelectedTextBlock = textBlock;
            mousePosition = e.GetPosition(textBlock);
            textBlock.CaptureMouse();
        }

        private void TextBlock_MouseMove(object sender, MouseEventArgs e)
        {
            if (currentSelectedTextBlock != null && currentSelectedTextBlock.IsMouseCaptured)
            {
                System.Windows.Point newPosition = e.GetPosition(ImageCanvas);
                Canvas.SetLeft(currentSelectedTextBlock, newPosition.X - mousePosition.X);
                Canvas.SetTop(currentSelectedTextBlock, newPosition.Y - mousePosition.Y);
            }
        }

        private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (currentSelectedTextBlock != null)
            {
                currentSelectedTextBlock.ReleaseMouseCapture();
                currentSelectedTextBlock = null;


            }
        }

        // פונקציה לשמירת התמונה עם הטקסט כקובץ PNG
        private void SaveAsPNGButton_Click(object sender, RoutedEventArgs e)
        {
            SaveImage();
        }

        private void ExportCurrentImage_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // הנתיב של התמונה הנוכחית
                string currentImagePath = selectManga.ImagesPath[count];

                if (string.IsNullOrEmpty(currentImagePath) || !File.Exists(currentImagePath))
                {
                    MessageBox.Show("No image found for the current page.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // חלון לשמירת קובץ
                Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Export Current Image",
                    FileName = System.IO.Path.GetFileName(currentImagePath), // שם ברירת מחדל כמו המקור
                    Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.webp|All Files|*.*"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    // מעתיק את הקובץ ליעד שנבחר
                    File.Copy(currentImagePath, saveFileDialog.FileName, overwrite: true);

                    MessageBox.Show("Image exported successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error while exporting image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void ReplaceImageButton_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Select New Image",
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.webp"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    // הנתיב של התמונה הנוכחית
                    string oldImagePath = selectManga.ImagesPath[count];
                    string directoryPath = System.IO.Path.GetDirectoryName(oldImagePath);
                    string newFileName = System.IO.Path.GetFileName(openFileDialog.FileName);
                    string newFilePath = System.IO.Path.Combine(directoryPath, newFileName);

                    // אם קובץ בשם זהה כבר קיים, צור שם חדש
                    int i = 1;
                    while (File.Exists(newFilePath))
                    {
                        string fileNameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(openFileDialog.FileName);
                        string ext = System.IO.Path.GetExtension(openFileDialog.FileName);
                        newFilePath = System.IO.Path.Combine(directoryPath, $"{fileNameWithoutExt}_{i}{ext}");
                        i++;
                    }

                    // העתקת התמונה החדשה לתיקייה של המקור
                    File.Copy(openFileDialog.FileName, newFilePath);

                    // טעינת התמונה החדשה ל־ImageManga
                    BitmapImage newImage = new BitmapImage();
                    newImage.BeginInit();
                    newImage.UriSource = new Uri(newFilePath, UriKind.Absolute);
                    newImage.CacheOption = BitmapCacheOption.OnLoad;
                    newImage.EndInit();
                    ImageManga.Source = newImage;

                    // מחיקת התמונה הישנה (אם קיימת)
                    if (!string.IsNullOrEmpty(oldImagePath) && File.Exists(oldImagePath))
                    {
                        try
                        {
                            File.Delete(oldImagePath);
                        }
                        catch (Exception delEx)
                        {
                            MessageBox.Show($"Couldn't delete old image: {delEx.Message}", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }

                    // עדכון הנתיב ברשימה
                    selectManga.ImagesPath[count] = newFilePath;

                    // עדכון DB
                    dbManager.GetCollection().Update(selectManga);

                    // איפוס Undo/Redo
                    _undoStack = new List<System.Windows.Media.Imaging.WriteableBitmap>();
                    _redoStack = new List<System.Windows.Media.Imaging.WriteableBitmap>();

                    messagesEdit.Content = "Image replaced successfully, page " + count.ToString();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error while replacing image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public void SaveImage()
        {
            if (ImageManga.Source == null)
            {
                MessageBox.Show("No image to save.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                // Get the original image path
                string originalImagePath = selectManga.ImagesPath[count];

                // Create a temporary BitmapImage to get original file dimensions
                BitmapImage tempBitmap = new BitmapImage();
                tempBitmap.BeginInit();
                tempBitmap.UriSource = new Uri(originalImagePath, UriKind.Absolute);
                tempBitmap.CacheOption = BitmapCacheOption.OnLoad;
                tempBitmap.EndInit();

                int originalWidth = tempBitmap.PixelWidth;
                int originalHeight = tempBitmap.PixelHeight;

                // Create the new file path
                string directoryPath = System.IO.Path.GetDirectoryName(originalImagePath);
                string originalFileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(originalImagePath);
                string newFilePath = System.IO.Path.Combine(directoryPath, originalFileNameWithoutExtension + "_translated.png");

                // Temporarily save the current transform
                var currentTransform = ImageCanvas.RenderTransform;
                ImageCanvas.RenderTransform = null;

                // Set the canvas size to the original image size
                ImageCanvas.Measure(new System.Windows.Size(originalWidth, originalHeight));
                ImageCanvas.Arrange(new Rect(0, 0, originalWidth, originalHeight));

                // Render the canvas to a Bitmap
                var renderTargetBitmap = new RenderTargetBitmap(
            originalWidth,
            originalHeight,
            96, 96, PixelFormats.Pbgra32);

                renderTargetBitmap.Render(ImageCanvas);

                // Restore the transform
                ImageCanvas.RenderTransform = currentTransform;

                // Save the file as PNG
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));

                using (var stream = new FileStream(newFilePath, FileMode.Create))
                {
                    encoder.Save(stream);
                }

                // Release the image before deletion
                ImageManga.Source = null;
                GC.Collect();
                GC.WaitForPendingFinalizers();

                // Delete the old file after creating the new one
                if (File.Exists(originalImagePath))
                {
                    File.Delete(originalImagePath);
                }

                // Update the new path in your local array
                selectManga.ImagesPath[count] = newFilePath;

                // Update the database with the new path
                dbManager.GetCollection().Update(selectManga);

                setImageManga();
                messagesEdit.Content = "Image saved successfully, in this page " + count.ToString();
                _undoStack = new List<System.Windows.Media.Imaging.WriteableBitmap>();
                _redoStack = new List<System.Windows.Media.Imaging.WriteableBitmap>();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while saving the image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {

            e.Handled = true;

            if (ImageScale == null || ImageTranslate == null) return;

            double zoomFactor = 1.1;
            double currentScale = ImageScale.ScaleX;
            System.Windows.Point mousePosition = e.GetPosition(ImageCanvas);

            if (e.Delta > 0) // הגדלה
            {
                currentScale *= zoomFactor;
            }
            else // הקטנה
            {
                currentScale /= zoomFactor;
            }

            // הגבלת הזום
            currentScale = Math.Max(0.2, Math.Min(5.0, currentScale));

            double scaleChange = currentScale / ImageScale.ScaleX;

            ImageTranslate.X = (ImageTranslate.X * scaleChange) - (mousePosition.X * scaleChange - mousePosition.X);
            ImageTranslate.Y = (ImageTranslate.Y * scaleChange) - (mousePosition.Y * scaleChange - mousePosition.Y);

            ImageScale.ScaleX = currentScale;
            ImageScale.ScaleY = currentScale;

            // הגבלת התזוזה כדי שלא תצא מהתמונה
            LimitTranslation();

        }

        // פונקציה להגבלת תזוזת התמונה
        private void LimitTranslation()
        {
            double scaledImageWidth = ImageManga.Source.Width * ImageScale.ScaleX;
            double scaledImageHeight = ImageManga.Source.Height * ImageScale.ScaleY;

            double viewportWidth = MangaScrollViewer.ActualWidth;
            double viewportHeight = MangaScrollViewer.ActualHeight;

            // X
            if (scaledImageWidth > viewportWidth)
            {
                double minX = viewportWidth - scaledImageWidth;
                double maxX = 0;
                ImageTranslate.X = Math.Max(minX, Math.Min(maxX, ImageTranslate.X));
            }
            else
            {
                // אם התמונה קטנה מהמסך, מרכז אותה
                ImageTranslate.X = (viewportWidth - scaledImageWidth) / 2;
            }

            // Y
            if (scaledImageHeight > viewportHeight)
            {
                double minY = viewportHeight - scaledImageHeight;
                double maxY = 0;
                ImageTranslate.Y = Math.Max(minY, Math.Min(maxY, ImageTranslate.Y));
            }
            else
            {
                ImageTranslate.Y = (viewportHeight - scaledImageHeight) / 2;
            }
        }

        // התחל גרירה בלחיצה על כפתור העכבר השמאלי
        private void ScrollViewer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var scrollViewer = sender as ScrollViewer;
            _isDragging = true;
            _lastMousePosition = e.GetPosition(scrollViewer);
            scrollViewer.CaptureMouse();
        }

        // הזז את התוכן של ה-ScrollViewer תוך כדי גרירה
        private void ScrollViewer_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                var scrollViewer = sender as ScrollViewer;
                // קבל את מיקום העכבר החדש ביחס ל-ScrollViewer
                System.Windows.Point currentMousePosition = e.GetPosition(scrollViewer);

                // חשב את הפרש התזוזה של העכבר
                double deltaX = currentMousePosition.X - _lastMousePosition.X;
                double deltaY = currentMousePosition.Y - _lastMousePosition.Y;

                // מימדי התמונה הנוכחיים לאחר זום
                double scaledImageWidth = ImageManga.Source.Width * ImageScale.ScaleX;
                double scaledImageHeight = ImageManga.Source.Height * ImageScale.ScaleY;

                // מימדי אזור התצוגה של ה-ScrollViewer
                double viewportWidth = scrollViewer.ActualWidth;
                double viewportHeight = scrollViewer.ActualHeight;

                // חישוב המיקום החדש
                double newTranslateX = ImageTranslate.X + deltaX;
                double newTranslateY = ImageTranslate.Y + deltaY;

                // --- הגבלת התזוזה האופקית (X) ---
                if (scaledImageWidth > viewportWidth)
                {
                    // אם התמונה גדולה מהמסך, הגבל את התזוזה לגבולות התמונה
                    double minTranslateX = viewportWidth - scaledImageWidth;
                    double maxTranslateX = 0;
                    newTranslateX = Math.Max(minTranslateX, Math.Min(maxTranslateX, newTranslateX));
                }
                else
                {
                    // אם התמונה קטנה מהמסך, מרכז אותה ואסור להזיז אותה
                    newTranslateX = (viewportWidth - scaledImageWidth) / 2;
                }

                // --- הגבלת התזוזה האנכית (Y) ---
                if (scaledImageHeight > viewportHeight)
                {
                    // אם התמונה גדולה מהמסך, הגבל את התזוזה לגבולות התמונה
                    double minTranslateY = viewportHeight - scaledImageHeight;
                    double maxTranslateY = 0;
                    newTranslateY = Math.Max(minTranslateY, Math.Min(maxTranslateY, newTranslateY));
                }
                else
                {
                    // אם התמונה קטנה מהמסך, מרכז אותה ואסור להזיז אותה
                    newTranslateY = (viewportHeight - scaledImageHeight) / 2;
                }

                // עדכון מיקום ההזזה (pan) של הקנבס
                ImageTranslate.X = newTranslateX;
                ImageTranslate.Y = newTranslateY;

                // עדכון מיקום העכבר האחרון
                _lastMousePosition = currentMousePosition;
            }
        }

        // הפסק גרירה עם שחרור כפתור העכבר
        private void ScrollViewer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var scrollViewer = sender as ScrollViewer;
            _isDragging = false;
            scrollViewer.ReleaseMouseCapture();
        }

        //
        private void FontSize_TextChanged(object sender, TextChangedEventArgs e)
        {
            double fontSize = 12;
            if (double.TryParse(FontSize.Text, out double parsedSize))
            {
                fontSize = parsedSize;
            }
            LabelSize.Content = "Font Size: " + fontSize;
        }



        //----
        private bool _isDrawing = false;
        private System.Windows.Media.Color _brushColor = System.Windows.Media.Colors.Red;
        private double _brushSize = 10.0;

        private bool _drawMode = false;
        private System.Windows.Point? _lastPoint = null;

        private System.Windows.Media.Imaging.WriteableBitmap _bitmap;
        private List<System.Windows.Media.Imaging.WriteableBitmap> _undoStack = new List<System.Windows.Media.Imaging.WriteableBitmap>();
        private List<System.Windows.Media.Imaging.WriteableBitmap> _redoStack = new List<System.Windows.Media.Imaging.WriteableBitmap>();

        private void DrawCircleAt(System.Windows.Point position)
        {
            if (_bitmap == null) return;
            int radius = (int)_brushSize;
            int cx = (int)position.X;
            int cy = (int)position.Y;
            System.Windows.Media.Color color = _brushColor;
            int x0 = System.Math.Max(cx - radius, 0);
            int x1 = System.Math.Min(cx + radius, _bitmap.PixelWidth - 1);
            int y0 = System.Math.Max(cy - radius, 0);
            int y1 = System.Math.Min(cy + radius, _bitmap.PixelHeight - 1);
            _bitmap.Lock();
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int dx = x - cx;
                    int dy = y - cy;
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        byte[] pixelData = { color.B, color.G, color.R, color.A };
                        _bitmap.WritePixels(new Int32Rect(x, y, 1, 1), pixelData, 4, 0);
                    }
                }
            }
            _bitmap.Unlock();
        }
        private void InitializeDrawingBitmap(BitmapImage source)
        {
            // 🟢 תיקון: יצירת WriteableBitmap חדש שניתן לצייר עליו, על בסיס התמונה שנטענה.
            // הפורמט Pbgra32 מאפשר פעולות ציור ישירות על הפיקסלים.
            _bitmap = new WriteableBitmap(source.PixelWidth, source.PixelHeight, 96, 96, PixelFormats.Pbgra32, null);

            // מעתיק את הפיקסלים של התמונה המקורית לתוך ה-WriteableBitmap החדש.
            _bitmap.WritePixels(new Int32Rect(0, 0, source.PixelWidth, source.PixelHeight),
                GetPixels(source), source.PixelWidth * 4, 0);

            ImageManga.Source = _bitmap;
        }

        // פונקציית עזר להעתקת פיקסלים מ-BitmapImage
        private byte[] GetPixels(BitmapImage source)
        {
            int width = source.PixelWidth;
            int height = source.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            source.CopyPixels(pixels, stride, 0);
            return pixels;
        }

        // 🟢 תיקון: שינוי סמן העכבר במצב ציור
        private void drewModeButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            _drawMode = !_drawMode;
            DrewModeButton.Content = _drawMode ? "drew mode on" : "drew mode off";
            if (_drawMode)
            {
                ImageManga.Cursor = Cursors.Cross;
            }
            else
            {
                ImageManga.Cursor = Cursors.Arrow;
            }
        }

        // 🟢 תיקון: אירועי העכבר מתייחסים ל-ImageManga ולא ל-Canvas
        private void ImageManga_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {

            if (_drawMode)
            {
                _isDrawing = true;
                System.Windows.Point current = e.GetPosition(ImageManga);
                SaveUndoState();
                DrawCircleAt(current);
                _lastPoint = current;
                e.Handled = true;
            }
        }

        private void ImageManga_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_isDrawing && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                System.Windows.Point current = e.GetPosition(ImageManga);
                if (_lastPoint != null)
                {
                    DrawOverlappingCircles(_lastPoint.Value, current);
                }
                _lastPoint = current;
            }
        }
        private void DrawOverlappingCircles(System.Windows.Point start, System.Windows.Point end)
        {
            double distance = System.Math.Sqrt(System.Math.Pow(end.X - start.X, 2) + System.Math.Pow(end.Y - start.Y, 2));
            double step = _brushSize * 0.2;
            int steps = (int)(distance / step);
            if (steps == 0) steps = 1;
            double dx = (end.X - start.X) / steps;
            double dy = (end.Y - start.Y) / steps;
            for (int i = 0; i <= steps; i++)
            {
                System.Windows.Point p = new System.Windows.Point(start.X + dx * i, start.Y + dy * i);
                DrawCircleAt(p);
            }
        }

        private void ImageManga_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_isDrawing)
            {
                SaveUndoState();
            }
            _isDrawing = false;
            _lastPoint = null;
        }

        // 🟢 תיקון: העתקת מצב ה-bitmap בצורה יעילה
        private void SaveUndoState()
        {
            var clone = new System.Windows.Media.Imaging.WriteableBitmap(_bitmap);
            _undoStack.Add(clone);
            _redoStack.Clear();
        }

        // 🟢 תיקון: עדכון ה-Source של ה-ImageManga במקום הוספת רכיב חדש
        private void UndoLastLine()
        {
            if (_undoStack.Count > 0)
            {
                _redoStack.Add(new WriteableBitmap(_bitmap)); // שמור את המצב הנוכחי ב־redo
                var last = _undoStack[_undoStack.Count - 1];
                _bitmap = new WriteableBitmap(last);
                ImageManga.Source = _bitmap;
                _undoStack.RemoveAt(_undoStack.Count - 1);
            }
        }



        private void RedoLastLine()
        {
            if (_redoStack.Count > 0)
            {
                var last = _redoStack[_redoStack.Count - 1];
                _undoStack.Add(new System.Windows.Media.Imaging.WriteableBitmap(_bitmap));
                _bitmap = last;
                ImageManga.Source = _bitmap;
                _redoStack.RemoveAt(_redoStack.Count - 1);
            }
        }
        private void ColorBrush_SelectedColorChanged(object sender, RoutedPropertyChangedEventArgs<System.Windows.Media.Color?> e)
        {
            // מעדכן את צבע המברשת במחלקה בכל פעם שהמשתמש בוחר צבע חדש
            if (e.NewValue.HasValue)
            {
                _brushColor = e.NewValue.Value;
            }
        }




        private void FontSizeBrush_TextChanged(object sender, TextChangedEventArgs e)
        {
            double fontSize = 12;
            if (double.TryParse(FontSizeBrush.Text, out double parsedSize))
            {
                _brushSize = parsedSize;
            }
            LabelSizeBrush.Content = "Brush Size: " + parsedSize;
        }

        //---
        private void FitImageToScrollViewer()
        {
            // וודא שהתמונה נטענה לפני שמנסים לקבל את הממדים שלה
            if (ImageManga.Source == null) return;

            // קבל את הממדים של אזור התצוגה של ה-ScrollViewer
            double scrollViewerViewportWidth = MangaScrollViewer.ActualWidth;
            double scrollViewerViewportHeight = MangaScrollViewer.ActualHeight;

            // קבל את הממדים הטבעיים (המקוריים) של התמונה
            double imageNaturalWidth = ImageManga.Source.Width;
            double imageNaturalHeight = ImageManga.Source.Height;

            // בדיקה למקרים שבהם הממדים עדיין לא זמינים או לא חוקיים
            if (scrollViewerViewportWidth == 0 || scrollViewerViewportHeight == 0 ||
                imageNaturalWidth == 0 || imageNaturalHeight == 0)
            {
                return;
            }

            // חשב את פקטורי הקנה מידה (סקייל) עבור רוחב וגובה
            double scaleX = scrollViewerViewportWidth / imageNaturalWidth;
            double scaleY = scrollViewerViewportHeight / imageNaturalHeight;

            // השתמש בפקטור הקנה מידה הקטן יותר כדי להבטיח שכל התמונה תיכנס לתצוגה
            double scale = Math.Min(scaleX, scaleY);

            // החל את הקנה מידה הראשוני על התמונה
            ImageScale.ScaleX = scale;
            ImageScale.ScaleY = scale;

            // מרכז את הקנבס
            double offsetX = (MangaScrollViewer.ActualWidth - (ImageManga.Source.Width * scale)) / 2;
            double offsetY = (MangaScrollViewer.ActualHeight - (ImageManga.Source.Height * scale)) / 2;

            // החל את ההזזה על הקנבס
            ImageTranslate.X = offsetX;
            ImageTranslate.Y = offsetY;
        }


        // אירוע המופעל כאשר גודל ה-ScrollViewer משתנה (לדוגמה, שינוי גודל חלון)
        private void MangaScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // קרא לפונקציה כדי להתאים את התמונה שוב
            FitImageToScrollViewer();
        }



        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (ExportFormatComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string format = selectedItem.Content.ToString();

                if (format == "PDF")
                {
                    ExportPdfButton_Click(sender, e);   // מפעיל את הפונקציה של PDF
                }
                else if (format == "HTML")
                {
                    ExportHtmlButton_Click(sender, e);  // מפעיל את הפונקציה של HTML
                }
                else if (format == "JSON")
                {
                    ExportJsonButton_Click(sender, e);
                }
                else if (format == "HtmlSkeleton")
                {
                    ExportHtmlSkeletonButton_Click(sender, e);
                }
                else if (format == "HtmlWithJsonFromSkeleton")
                {
                    ExportHtmlAddJsonFromSkeletonButton_Click(sender, e);
                }
                else if (format == "ImageAntTexts")
                {
                    ExportMangaData(sender, e);
                }
                else if (format == "JsonOnlyText")
                {
                    ExportTextsToJson_Click(sender, e);
                }
                else if (format == "JsonOnlyImages")
                {
                    ExportAllImages(sender, e);
                }
                else if (format == "CurrentImages")
                {
                    ExportCurrentImage_Click(sender, e);
                }

            }
        }

        //PDF יוצא התמונות כ
        private void ExportPdfButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga == null || selectManga.ImagesPath == null || selectManga.ImagesPath.Count == 0)
            {
                messagesEdit.Content = "error in Export wait";
                return;
            }

            messagesEdit.Content = "process Export wait !";
            messagesEdit.Foreground = System.Windows.Media.Brushes.Red;

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF files (*.pdf)|*.pdf",
                Title = "Save File PDF",
                FileName = $"{selectManga.chapter}.pdf"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    QuestPDF.Fluent.Document.Create(container =>
                    {
                        foreach (var imagePath in selectManga.ImagesPath)
                        {
                            byte[] imageBytes;

                            // בדיקה אם הקובץ הוא WebP
                            if (imagePath.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                            {
                                // אם כן, משתמשים ב-Magick.NET כדי להמיר אותו
                                using (var image = new MagickImage(imagePath))
                                {
                                    // ממירים את התמונה ל-PNG בזיכרון
                                    imageBytes = image.ToByteArray(MagickFormat.Png);
                                }
                            }
                            else
                            {
                                // אם לא, קוראים את התמונה כרגיל
                                imageBytes = File.ReadAllBytes(imagePath);
                            }

                            // יוצר אובייקט Image כדי לקבל את המימדים
                            using (var img = System.Drawing.Image.FromStream(new MemoryStream(imageBytes)))
                            {
                                var customPageSize = new QuestPDF.Helpers.PageSize(img.Width, img.Height);

                                container.Page(page =>
                                {
                                    page.Size(customPageSize);
                                    page.Margin(0);
                                    page.Content().Image(imageBytes).FitArea();
                                });
                            }
                        }
                    })
                    .GeneratePdf(saveFileDialog.FileName);

                    messagesEdit.Content = "File Export wait success !";
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                    MessageBox.Show($"this path: {saveFileDialog.FileName}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"error in Export: {ex.Message}");
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;

                }
            }
        }


        private void ExportHtmlSkeletonButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga == null || selectManga.ImagesPath == null || selectManga.ImagesPath.Count == 0)
            {
                messagesEdit.Content = "Error: No manga selected or no pictures";
                messagesEdit.Foreground = System.Windows.Media.Brushes.Red;
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "HTML files (*.html)|*.html",
                Title = "Save file HTML",
                FileName = "HtmlSkelet.html"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var imagesData = new List<string>();
                    foreach (var imagePath in selectManga.ImagesPath)
                    {
                        string ext = System.IO.Path.GetExtension(imagePath).ToLower();
                        byte[] imageBytes = File.ReadAllBytes(imagePath);
                        string mimeType = ext switch
                        {
                            ".jpg" or ".jpeg" => "image/jpeg",
                            ".png" => "image/png",
                            ".gif" => "image/gif",
                            ".webp" => "image/webp",
                            _ => "application/octet-stream"
                        };
                        string base64 = Convert.ToBase64String(imageBytes);
                        imagesData.Add($"data:{mimeType};base64,{base64}");
                    }

                    var exportData = new
                    {
                        MangaChapter = selectManga.chapter,
                        Database = selectionDB?.Replace(".DB", "", StringComparison.OrdinalIgnoreCase),
                        Table = selectionTable,
                        Images = imagesData
                    };

                    var mangaDataArray = new[] { exportData };
                    string jsonData = System.Text.Json.JsonSerializer.Serialize(mangaDataArray, new System.Text.Json.JsonSerializerOptions
                    {
                        WriteIndented = true
                    });

                    var sb = new StringBuilder();

                    sb.AppendLine("<!DOCTYPE html>");
                    sb.AppendLine("<html lang='en'>");
                    sb.AppendLine("<head>");
                    sb.AppendLine("<meta charset='UTF-8'>");
                    sb.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'>");
                    sb.AppendLine("<title>Manga Reader</title>");
                    sb.AppendLine("<style>");
                    sb.AppendLine("body { margin:0; display:flex; height:100vh; background:#f5f5f5; font-family:Arial,sans-serif; }");
                    sb.AppendLine("#sidebar { width:220px; background:#fff; border-right:1px solid #ccc; padding:10px; display:flex; flex-direction:column; }");
                    sb.AppendLine("#searchBox { padding:6px; margin-bottom:10px; border:1px solid #ccc; border-radius:4px; }");
                    sb.AppendLine("#chapterList { flex:1; overflow-y:auto; }");
                    sb.AppendLine("#chapterList div { padding:6px; cursor:pointer; border-bottom:1px solid #eee; }");
                    sb.AppendLine("#chapterList div:hover { background:#ddd; }");
                    sb.AppendLine("#main { flex:1; display:flex; flex-direction:column; align-items:center; justify-content:center; }");
                    sb.AppendLine("#viewer { flex:1; display:flex; align-items:center; justify-content:center; width:100%; position:relative; background:#000; user-select:none; overflow:hidden; }");
                    sb.AppendLine("img { max-width:90%; max-height:90%; transition: transform 0.2s ease, opacity 0.5s ease; cursor: grab; }");
                    sb.AppendLine("#pageIndicator { margin:10px; }");
                    sb.AppendLine("#controls { margin:10px; display:flex; gap:10px; align-items:center; }");
                    sb.AppendLine("#autoplayTime { width:60px; }");
                    sb.AppendLine("#progressBarContainer { width:120px; height:10px; background:rgba(0,0,0,0.2); border-radius:5px; overflow:hidden; }");
                    sb.AppendLine("#progressBar { width:0%; height:100%; background:#ffeb3b; transition: width 0.05s linear; }");
                    sb.AppendLine("</style>");
                    sb.AppendLine("</head>");
                    sb.AppendLine("<body>");
                    sb.AppendLine("<div id='sidebar'>");
                    sb.AppendLine("<input type='text' id='searchBox' placeholder='Search chapter...' />");
                    sb.AppendLine("<div id='chapterList'></div>");
                    sb.AppendLine("</div>");
                    sb.AppendLine("<div id='main'>");
                    sb.AppendLine("<div id='pageIndicator'></div>");
                    sb.AppendLine("<div id='viewer'></div>");
                    sb.AppendLine("<div id='controls'>");
                    sb.AppendLine("<button onclick='prevPage()'>⬅ Prev</button>");
                    sb.AppendLine("<button onclick='nextPage()'>Next ➡</button>");
                    sb.AppendLine("<button id='autoplayBtn'>Autoplay: No</button>");
                    sb.AppendLine("<input id='autoplayTime' type='number' value='5' min='1' />");
                    sb.AppendLine("<div id='progressBarContainer'><div id='progressBar'></div></div>");
                    sb.AppendLine("</div>");
                    sb.AppendLine("</div>");
                    sb.AppendLine("<script>");
                    sb.AppendLine($"const mangaDataArray = {jsonData};");

                    sb.AppendLine(@"
let currentChapterIndex = 0;
let currentIndex = 0;
let images = [];
let scale = 1, originX = 0, originY = 0;
let isDragging = false, startX = 0, startY = 0;
let autoplayInterval = null;
let progressInterval = null;

const viewer = document.getElementById('viewer');
const pageIndicator = document.getElementById('pageIndicator');
const chapterList = document.getElementById('chapterList');
const searchBox = document.getElementById('searchBox');
const autoplayBtn = document.getElementById('autoplayBtn');
const autoplayTimeInput = document.getElementById('autoplayTime');
const progressBar = document.getElementById('progressBar');

function updatePageIndicator() {
    if (images.length > 0) {
        pageIndicator.innerText = `Chapter ${mangaDataArray[currentChapterIndex].MangaChapter || currentChapterIndex+1} - Page ${currentIndex+1} / ${images.length}`;
    } else {
        pageIndicator.innerText = '';
    }
}

function showImage(index) {
    if(index<0 || index>=images.length) return;
    currentIndex = index;
    viewer.innerHTML = '';

    let wrapper = document.createElement('div');
    wrapper.style.position = 'relative';
    wrapper.style.width = '100%';
    wrapper.style.height = '100%';
    wrapper.style.display = 'flex';
    wrapper.style.alignItems = 'center';
    wrapper.style.justifyContent = 'center';
    wrapper.style.overflow = 'hidden';

    let img = document.createElement('img');
    img.src = images[currentIndex];
    img.style.opacity=0;
    wrapper.appendChild(img);
    viewer.appendChild(wrapper);

    setTimeout(()=> img.style.opacity=1, 50);
    scale=1; originX=0; originY=0; updateTransform();
    updatePageIndicator();
    resetProgress();
}

function updateTransform() {
    const wrapper = viewer.querySelector('div');
    if(wrapper) {
        wrapper.style.transform = `translate(${originX}px,${originY}px) scale(${scale})`;
    }
}

function resetProgress() {
    progressBar.style.width='0%';
    if(progressInterval) clearInterval(progressInterval);
    if(autoplayInterval) startProgress();
}

function startProgress() {
    let interval = Math.max(parseInt(autoplayTimeInput.value),1)*1000;
    let start=Date.now();
    progressInterval=setInterval(()=>{
        let pct=(Date.now()-start)/interval*100;
        progressBar.style.width=Math.min(pct,100)+'%';
    },50);
}

function prevPage() { if(currentIndex>0) showImage(currentIndex-1); }
function nextPage() { if(currentIndex<images.length-1) showImage(currentIndex+1); }

function loadChapter(chapterIndex) {
    if(chapterIndex<0 || chapterIndex>=mangaDataArray.length) return;
    currentChapterIndex=chapterIndex;
    images = mangaDataArray[chapterIndex].Images || [];
    currentIndex=0;
    showImage(currentIndex);
}

function buildChapterList() {
    chapterList.innerHTML='';
    mangaDataArray.forEach((chapter,index)=>{
        const div = document.createElement('div');
        div.innerText = `Chapter ${chapter.MangaChapter || index+1}`;
        div.addEventListener('click', ()=> loadChapter(index));
        chapterList.appendChild(div);
    });
}

searchBox.addEventListener('input',()=>{
    const q = searchBox.value.toLowerCase();
    Array.from(chapterList.children).forEach(div=>{
        div.style.display = div.innerText.toLowerCase().includes(q)?'block':'none';
    });
});

// Block values below 1 for autoplay
autoplayTimeInput.addEventListener('input', () => {
    if (autoplayTimeInput.value < 1) autoplayTimeInput.value = 1;
});

// 🌟 זום וגרירה
viewer.addEventListener('wheel', e => { e.preventDefault(); scale += e.deltaY*-0.001; scale=Math.min(Math.max(0.5,scale),5); updateTransform(); });
viewer.addEventListener('mousedown', e => { if(!viewer.querySelector('div')) return; isDragging=true; startX=e.clientX-originX; startY=e.clientY-originY; });
document.addEventListener('mousemove', e => { if(!isDragging) return; originX=e.clientX-startX; originY=e.clientY-startY; updateTransform(); });
document.addEventListener('mouseup', e => { isDragging=false; });

// 🌟 Autoplay
autoplayBtn.addEventListener('click', ()=>{
    if(autoplayInterval){
        clearInterval(autoplayInterval);
        autoplayInterval=null;
        clearInterval(progressInterval);
        progressBar.style.width='0%';
        autoplayBtn.innerText='Autoplay: No';
    } else {
        let interval = Math.max(parseInt(autoplayTimeInput.value),1)*1000;
        autoplayInterval = setInterval(()=>{
            if(currentIndex<images.length-1) showImage(currentIndex+1);
            else showImage(0);
        }, interval);
        autoplayBtn.innerText='Autoplay: Yes';
        startProgress();
    }
});

// 🌟 Keyboard navigation only
document.addEventListener('keydown', e => {
    if(e.key === 'ArrowLeft') prevPage();
    if(e.key === 'ArrowRight') nextPage();
});

buildChapterList();
loadChapter(0);
");

                    sb.AppendLine("</script>");
                    sb.AppendLine("</body>");
                    sb.AppendLine("</html>");

                    File.WriteAllText(saveFileDialog.FileName, sb.ToString(), Encoding.UTF8);

                    messagesEdit.Content = "file HTML created successfully";
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                    MessageBox.Show($"File saved at: {saveFileDialog.FileName}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error creating file: {ex.Message}");
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                }
            }
        }



        private void ExportHtmlButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga == null || selectManga.ImagesPath == null || selectManga.ImagesPath.Count == 0)
            {
                messagesEdit.Content = "error in Export wait";
                return;
            }

            messagesEdit.Content = "process Export wait !";
            messagesEdit.Foreground = System.Windows.Media.Brushes.Red;

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "HTML files (*.html)|*.html",
                Title = "Save File HTML",
                FileName = $"{selectManga.chapter}.html"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var sb = new StringBuilder();
                    string pageTitle = $"{selectionDB} - {selectionTable}";

                    sb.AppendLine("<!DOCTYPE html>");
                    sb.AppendLine("<html lang=\"en\">");
                    sb.AppendLine("<head>");
                    sb.AppendLine("<meta charset=\"UTF-8\">");
                    sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
                    sb.AppendLine($"<title>{pageTitle}</title>");
                    sb.AppendLine("<style>");
                    sb.AppendLine("body { background-color: black; color: white; margin:0; display:flex; flex-direction:column; align-items:center; justify-content:flex-start; height:100vh; overflow:hidden; }");
                    sb.AppendLine("h1 { color: yellow; text-align: center; margin: 10px 0; }");
                    sb.AppendLine("#topControls { display:flex; flex-direction:row; align-items:center; justify-content:center; gap:15px; margin-bottom:10px; }");
                    sb.AppendLine("#pageIndicator { font-size:18px; color:white; }");
                    sb.AppendLine("#autoplayBtn { padding:5px 10px; font-size:16px; cursor:pointer; background: rgba(255,255,255,0.5); border:none; border-radius:5px; transition: background 0.2s; }");
                    sb.AppendLine("#autoplayBtn:hover { background: rgba(255,255,255,0.8); }");
                    sb.AppendLine("#autoplayTime { width:50px; padding:3px; border-radius:5px; border:none; font-size:14px; text-align:center; }");
                    sb.AppendLine("#progressBarContainer { width:100px; height:8px; background: rgba(255,255,255,0.3); border-radius:5px; overflow:hidden; }");
                    sb.AppendLine("#progressBar { height:100%; width:0%; background: yellow; transition: width 0.1s linear; }");
                    sb.AppendLine("#viewer { flex:1; display:flex; align-items:center; justify-content:center; width:100%; overflow:hidden; position:relative; }");
                    sb.AppendLine("img { max-width: 90%; max-height: 90vh; cursor: grab; transition: transform 0.2s ease, opacity 0.5s ease; opacity:1; position:absolute; }");
                    sb.AppendLine(".nav-btn { position: fixed; top: 50%; transform: translateY(-50%); background: rgba(255,255,255,0.4); border:none; font-size:28px; cursor:pointer; padding:20px; border-radius:50%; transition: background 0.2s; }");
                    sb.AppendLine(".nav-btn:hover { background: rgba(255,255,255,0.8); }");
                    sb.AppendLine("#prevBtn { left: 50px; }");
                    sb.AppendLine("#nextBtn { right: 50px; }");
                    sb.AppendLine("</style>");
                    sb.AppendLine("</head>");
                    sb.AppendLine("<body>");
                    sb.AppendLine($"<h1>{pageTitle}</h1>");
                    sb.AppendLine("<div id='topControls'>");
                    sb.AppendLine("<div id='pageIndicator'>Page 1/1</div>");
                    sb.AppendLine("<button id='autoplayBtn'>Autoplay: No</button>");
                    sb.AppendLine("<input id='autoplayTime' type='number' value='20' min='1' />");
                    sb.AppendLine("<div id='progressBarContainer'><div id='progressBar'></div></div>");
                    sb.AppendLine("</div>");
                    sb.AppendLine("<div id='viewer'></div>");
                    sb.AppendLine("<button id='prevBtn' class='nav-btn'>&#8592;</button>");
                    sb.AppendLine("<button id='nextBtn' class='nav-btn'>&#8594;</button>");
                    sb.AppendLine("<script>");
                    sb.AppendLine("let images = [];");
                    int idx = 0;
                    foreach (var imagePath in selectManga.ImagesPath)
                    {
                        string ext = System.IO.Path.GetExtension(imagePath).ToLower();
                        byte[] imageBytes = File.ReadAllBytes(imagePath);
                        string mimeType = ext switch
                        {
                            ".jpg" or ".jpeg" => "image/jpeg",
                            ".png" => "image/png",
                            ".gif" => "image/gif",
                            ".webp" => "image/webp",
                            _ => "application/octet-stream"
                        };
                        string base64 = Convert.ToBase64String(imageBytes);
                        sb.AppendLine($"images[{idx}] = \"data:{mimeType};base64,{base64}\";");
                        idx++;
                    }

                    sb.AppendLine("let currentIndex = 0;");
                    sb.AppendLine("const viewer = document.getElementById('viewer');");
                    sb.AppendLine("const pageIndicator = document.getElementById('pageIndicator');");
                    sb.AppendLine("let scale = 1, originX = 0, originY = 0;");
                    sb.AppendLine("let isDragging = false, startX = 0, startY = 0;");
                    sb.AppendLine("let autoplayInterval = null, progressInterval = null;");
                    sb.AppendLine("const progressBar = document.getElementById('progressBar');");

                    sb.AppendLine("function updatePageIndicator(){ pageIndicator.innerText = `Page ${currentIndex+1}/${images.length}`; }");
                    sb.AppendLine("function showImage(index){ if(index<0||index>=images.length) return; currentIndex=index; viewer.innerHTML=''; let img=document.createElement('img'); img.src=images[currentIndex]; img.style.opacity=0; viewer.appendChild(img); setTimeout(()=>{ img.style.opacity=1; },50); scale=1; originX=0; originY=0; updateTransform(); updatePageIndicator(); resetProgress(); }");
                    sb.AppendLine("function updateTransform(){ const img=viewer.querySelector('img'); if(img) img.style.transform=`translate(${originX}px, ${originY}px) scale(${scale})`; }");
                    sb.AppendLine("function resetProgress(){ progressBar.style.width='0%'; if(progressInterval) clearInterval(progressInterval); if(autoplayInterval) startProgress(); }");
                    sb.AppendLine("function startProgress(){ let interval = Math.max(parseInt(document.getElementById('autoplayTime').value),1)*1000; let start=Date.now(); progressInterval=setInterval(()=>{ let pct=(Date.now()-start)/interval*100; progressBar.style.width=Math.min(pct,100)+'%'; },50); }");

                    sb.AppendLine("document.getElementById('prevBtn').addEventListener('click',()=>{ if(currentIndex>0) showImage(currentIndex-1); });");
                    sb.AppendLine("document.getElementById('nextBtn').addEventListener('click',()=>{ if(currentIndex<images.length-1) showImage(currentIndex+1); });");

                    sb.AppendLine("viewer.addEventListener('wheel', e=>{ e.preventDefault(); scale+=e.deltaY*-0.001; scale=Math.min(Math.max(0.5,scale),5); updateTransform(); });");
                    sb.AppendLine("viewer.addEventListener('mousedown', e=>{ if(!viewer.querySelector('img')) return; isDragging=true; startX=e.clientX-originX; startY=e.clientY-originY; viewer.querySelector('img').style.cursor='grabbing'; });");
                    sb.AppendLine("document.addEventListener('mousemove', e=>{ if(!isDragging) return; originX=e.clientX-startX; originY=e.clientY-startY; updateTransform(); });");
                    sb.AppendLine("document.addEventListener('mouseup', e=>{ isDragging=false; if(viewer.querySelector('img')) viewer.querySelector('img').style.cursor='grab'; });");

                    sb.AppendLine("const autoplayBtn=document.getElementById('autoplayBtn');");
                    sb.AppendLine("const autoplayTimeInput=document.getElementById('autoplayTime');");
                    sb.AppendLine("autoplayBtn.addEventListener('click', function(){");
                    sb.AppendLine("  if(autoplayInterval){ clearInterval(autoplayInterval); autoplayInterval=null; clearInterval(progressInterval); progressBar.style.width='0%'; autoplayBtn.innerText='Autoplay: No'; }");
                    sb.AppendLine("  else{ let interval=Math.max(parseInt(autoplayTimeInput.value),1)*1000; autoplayInterval=setInterval(()=>{ if(currentIndex<images.length-1) showImage(currentIndex+1); else showImage(0); }, interval); autoplayBtn.innerText='Autoplay: Yes'; startProgress(); }");
                    sb.AppendLine("});");

                    sb.AppendLine("autoplayTimeInput.addEventListener('input', ()=>{ if(parseInt(autoplayTimeInput.value)<1) autoplayTimeInput.value='1'; });");

                    sb.AppendLine("showImage(0);");
                    sb.AppendLine("</script>");

                    sb.AppendLine("</body>");
                    sb.AppendLine("</html>");

                    File.WriteAllText(saveFileDialog.FileName, sb.ToString(), Encoding.UTF8);

                    messagesEdit.Content = "File Export wait success !";
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                    MessageBox.Show($"this path: {saveFileDialog.FileName}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"error in Export: {ex.Message}");
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                }
            }
        }


        private void ExportTextsToJson_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga == null || selectManga.Texts == null || selectManga.Texts.Count == 0)
            {
                MessageBox.Show("No texts to export.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // יצירת תיבת דו-שיח לשמירת קובץ
            Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON Files (*.json)|*.json",
                Title = "Save Texts JSON File",
                FileName = $"{selectManga.chapter}_texts.json"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    // המרה של רשימת הטקסטים ל-JSON
                    string jsonString = System.Text.Json.JsonSerializer.Serialize(selectManga.Texts, new System.Text.Json.JsonSerializerOptions
                    {
                        WriteIndented = true // יצירת קובץ קריא יותר
                    });

                    // שמירת המחרוזת לקובץ
                    System.IO.File.WriteAllText(saveFileDialog.FileName, jsonString);

                    MessageBox.Show($"Texts exported successfully to: {saveFileDialog.FileName}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"An error occurred while exporting: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportJsonButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga == null || selectManga.ImagesPath == null || selectManga.ImagesPath.Count == 0)
            {
                messagesEdit.Content = "Error: No manga selected or no images.";
                return;
            }

            messagesEdit.Content = "Processing export to JSON...";
            messagesEdit.Foreground = System.Windows.Media.Brushes.Red;

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json",
                Title = "Save File JSON",
                FileName = $"{selectManga.chapter}.json"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var imagesData = new List<string>();

                    foreach (var imagePath in selectManga.ImagesPath)
                    {
                        string ext = System.IO.Path.GetExtension(imagePath).ToLower();
                        byte[] imageBytes = File.ReadAllBytes(imagePath);
                        string mimeType = ext switch
                        {
                            ".jpg" or ".jpeg" => "image/jpeg",
                            ".png" => "image/png",
                            ".gif" => "image/gif",
                            ".webp" => "image/webp",
                            _ => "application/octet-stream"
                        };
                        string base64 = Convert.ToBase64String(imageBytes);
                        imagesData.Add($"data:{mimeType};base64,{base64}");
                    }

                    var exportData = new
                    {
                        MangaChapter = selectManga.chapter,
                        Database = selectionDB,
                        Table = selectionTable,
                        Images = imagesData
                    };

                    string jsonString = System.Text.Json.JsonSerializer.Serialize(exportData, new System.Text.Json.JsonSerializerOptions
                    {
                        WriteIndented = true
                    });

                    File.WriteAllText(saveFileDialog.FileName, jsonString, Encoding.UTF8);

                    messagesEdit.Content = "Export to JSON successful!";
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                    MessageBox.Show($"JSON saved at: {saveFileDialog.FileName}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error exporting JSON: {ex.Message}");
                    messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                }
            }
        }

        private void ExportHtmlAddJsonFromSkeletonButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga == null || selectManga.ImagesPath == null || selectManga.ImagesPath.Count == 0)
            {
                messagesEdit.Content = "שגיאה: לא נבחרה מנגה או שאין תמונות.";
                messagesEdit.Foreground = System.Windows.Media.Brushes.Red;
                return;
            }

            messagesEdit.Content = "מעבד ייצוא מתוך קובץ HTML קיים...";
            messagesEdit.Foreground = System.Windows.Media.Brushes.Red;

            // בוחרים את קובץ ה-Skeleton HTML
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "HTML files (*.html)|*.html",
                Title = "chose Skeleton HTML"
            };

            if (openFileDialog.ShowDialog() != true)
                return;

            string skeletonHtmlPath = openFileDialog.FileName;

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "HTML files (*.html)|*.html",
                Title = "שמור קובץ HTML עם JSON שנוסף",
                FileName = $"Manga_{selectManga.chapter}.html"
            };

            if (saveFileDialog.ShowDialog() != true)
                return;

            try
            {
                // שלב 1: יצירת נתוני JSON של הפרק החדש
                var imagesData = new List<string>();
                foreach (var imagePath in selectManga.ImagesPath)
                {
                    string ext = System.IO.Path.GetExtension(imagePath).ToLower();
                    byte[] imageBytes = File.ReadAllBytes(imagePath);
                    string mimeType = ext switch
                    {
                        ".jpg" or ".jpeg" => "image/jpeg",
                        ".png" => "image/png",
                        ".gif" => "image/gif",
                        ".webp" => "image/webp",
                        _ => "application/octet-stream"
                    };
                    string base64 = Convert.ToBase64String(imageBytes);
                    imagesData.Add($"data:{mimeType};base64,{base64}");
                }

                var newChapterData = new
                {
                    MangaChapter = selectManga.chapter,
                    Database = selectionDB,
                    Table = selectionTable,
                    Images = imagesData
                };

                // המרת האובייקט למחרוזת JSON
                string newChapterJson = System.Text.Json.JsonSerializer.Serialize(newChapterData, new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                });

                // שלב 2: קריאת קובץ ה-HTML הקיים, מציאת מערך ה-JSON והוספה של הפרק החדש
                string htmlContent = File.ReadAllText(skeletonHtmlPath, Encoding.UTF8);

                // מחפשים את המיקום של תחילת מערך ה-JSON (כלומר, מיד אחרי `const mangaDataArray = [`)
                string markerStart = "const mangaDataArray = [";
                int startIndex = htmlContent.IndexOf(markerStart);

                // מחפשים את סוף מערך ה-JSON (כלומר, מיד לפני `];`)
                string markerEnd = "];";
                int endIndex = htmlContent.IndexOf(markerEnd, startIndex);

                if (startIndex == -1 || endIndex == -1)
                {
                    MessageBox.Show("שגיאה: לא נמצאה נקודת ההוספה בקובץ ה-HTML. ודא שהקובץ מכיל את 'const mangaDataArray = [...]'");
                    return;
                }

                int arrayContentStartIndex = startIndex + markerStart.Length;
                string existingArrayContent = htmlContent.Substring(arrayContentStartIndex, endIndex - arrayContentStartIndex).Trim();

                string newArrayContent;
                if (string.IsNullOrWhiteSpace(existingArrayContent))
                {
                    // אם המערך ריק, מוסיפים את ה-JSON של הפרק החדש בלבד
                    newArrayContent = newChapterJson;
                }
                else
                {
                    // אם המערך אינו ריק, מוסיפים פסיק, שבירת שורה, ומיישרים את ה-JSON החדש
                    newArrayContent = $"{existingArrayContent},{Environment.NewLine}{newChapterJson}";
                }

                // מרכיבים מחדש את קובץ ה-HTML
                string newHtmlContent = htmlContent.Substring(0, arrayContentStartIndex) + newArrayContent + htmlContent.Substring(endIndex);

                // שומרים את הקובץ החדש
                File.WriteAllText(saveFileDialog.FileName, newHtmlContent, Encoding.UTF8);

                messagesEdit.Content = "קובץ HTML עם JSON שנוסף יוצא בהצלחה!";
                messagesEdit.Foreground = System.Windows.Media.Brushes.White;
                MessageBox.Show($"קובץ ה-HTML נשמר ב: {saveFileDialog.FileName}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאה בייצוא קובץ ה-HTML: {ex.Message}");
                messagesEdit.Foreground = System.Windows.Media.Brushes.White;
            }
        }



        private void TextDirectionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var comboBox = sender as ComboBox;
            if (comboBox == null)
            {
                return;
            }

            if (comboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                if (selectedItem.Content.ToString().Contains("RTL"))
                {
                    // הגדרת כיוון טקסט מימין לשמאל
                    Note.FlowDirection = System.Windows.FlowDirection.RightToLeft;
                    Translation.FlowDirection = System.Windows.FlowDirection.RightToLeft;
                }
                else
                {
                    // הגדרת כיוון טקסט משמאל לימין
                    Note.FlowDirection = System.Windows.FlowDirection.LeftToRight;
                    Translation.FlowDirection = System.Windows.FlowDirection.LeftToRight;
                }
            }
        }


        // משתנה בוליאני אחד שינהל את מצב הדוגם.
        private bool _isPickingColor = false;
        // משתנה כדי להבדיל בין מברשת לגופן.
        private bool _isBrushColor = false;

        // DLL Imports
        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("gdi32.dll")]
        public static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindowDC(IntPtr hWnd);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }


        // פונקציה אחידה להפעלת הדוגם.
        private void StartEyedropper()
        {
            _isPickingColor = true;
            Mouse.OverrideCursor = Cursors.Cross;

            // נרשם לאירועי העדכון והעכבר.
            CompositionTarget.Rendering += UpdateColorFromCursor;

            // חשוב: לרשום ברמה של החלון
            Application.Current.MainWindow.PreviewMouseLeftButtonDown += StopEyedropper;
        }

        // פונקציה אחידה לביטול הדוגם (עם sender + event).
        private void StopEyedropper(object sender, MouseButtonEventArgs e)
        {
            StopEyedropper();
        }

        private void StopEyedropper()
        {
            if (_isPickingColor)
            {
                _isPickingColor = false;
                Mouse.OverrideCursor = null;

                // נבטל את הרישום לאירועים.
                CompositionTarget.Rendering -= UpdateColorFromCursor;
                Application.Current.MainWindow.PreviewMouseLeftButtonDown -= StopEyedropper;
            }
        }

        // לוגיקה עבור כפתור דגימת צבע המברשת
        private void EyedropperButton_Click(object sender, RoutedEventArgs e)
        {
            // נבטל את הדוגם אם הוא כבר פועל.
            if (_isPickingColor)
            {
                StopEyedropper();
            }
            else
            {
                // נפעיל את הדוגם.
                StartEyedropper();
                // נשמור את מצב הבחירה הנוכחי: דגימת צבע למברשת.
                _isBrushColor = true;
            }
        }

        // לוגיקה עבור כפתור דגימת צבע הגופן.
        private void EyedropperFontButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isPickingColor)
            {
                StopEyedropper();
            }
            else
            {
                StartEyedropper();
                _isBrushColor = false;
            }
        }

        // פונקציית העדכון המאוחדת שמקבלת את הצבע מתחת לסמן.
        private void UpdateColorFromCursor(object sender, EventArgs e)
        {
            if (!_isPickingColor)
                return; // אם הדוגם לא פעיל, אל תעשה כלום.

            POINT p;
            if (GetCursorPos(out p))
            {
                IntPtr hdc = GetWindowDC(IntPtr.Zero);
                uint pixel = GetPixel(hdc, p.X, p.Y);

                byte r = (byte)(pixel & 0xFF);
                byte g = (byte)((pixel >> 8) & 0xFF);
                byte b = (byte)((pixel >> 16) & 0xFF);

                System.Windows.Media.Color pickedColor = System.Windows.Media.Color.FromRgb(r, g, b);

                // עדכון הצבע בהתאם לכפתור שנלחץ.
                if (_isBrushColor)
                {
                    // תחליף בשם הקונטרול שלך בפועל
                    ColorBrush2.SelectedColor = pickedColor;
                }
                else
                {
                    // תחליף בשם הקונטרול שלך בפועל
                    ColorPickerControl.SelectedColor = pickedColor;
                }
            }
        }

        private void Translator_TextChanged(object sender, TextChangedEventArgs e)
        {
            savaData();
        }

        private void ImportAllImages_Click(object sender, RoutedEventArgs e)
        {
            // בדיקה אם יש מאנגה נבחרת
            if (selectManga == null)
            {
                MessageBox.Show("Please select a manga first.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // הגדרת תיבת דו-שיח לבחירה של קבצים מרובים
            Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Select ALL Images to Import",
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.webp",
                Multiselect = true
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    // בדיקה ש-ID קיים לפני העדכון
                    if (string.IsNullOrEmpty(selectManga.id))
                    {
                        MessageBox.Show("Manga ID is missing. Cannot update.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // יצירת נתיב לתיקיית המנגה וניקוי התוכן הקיים
                    string mangaDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MyPath, selectManga.chapter);

                    // מוחק את התיקייה כולה ויוצר אותה מחדש כדי להבטיח ניקיון
                    if (System.IO.Directory.Exists(mangaDirectory))
                    {
                        System.IO.Directory.Delete(mangaDirectory, true);
                    }
                    System.IO.Directory.CreateDirectory(mangaDirectory);

                    List<string> newImageAbsolutePaths = new List<string>();
                    int fileCounter = 0;

                    // העתקת הקבצים החדשים לתיקייה ושמירת הנתיבים המלאים
                    foreach (string filePath in openFileDialog.FileNames.OrderBy(f => f))
                    {
                        string fileExtension = System.IO.Path.GetExtension(filePath);
                        string newFileName = $"page_{fileCounter:D3}{fileExtension}";
                        string destinationPath = System.IO.Path.Combine(mangaDirectory, newFileName);

                        // העתקת הקובץ לתיקייה החדשה
                        System.IO.File.Copy(filePath, destinationPath, true);

                        // **השינוי הקריטי:** שומרים את הנתיב המלא
                        newImageAbsolutePaths.Add(destinationPath);
                        fileCounter++;
                    }

                    // עדכון האובייקט בזיכרון עם הנתיבים המוחלטים החדשים
                    selectManga.ImagesPath = newImageAbsolutePaths;

                    // עדכון מסד הנתונים באופן מפורש על ידי ID
                    bool updated = dbManager.GetCollection().Update(selectManga);

                    if (updated)
                    {
                        messagesEdit.Content = "All images imported and updated successfully.";
                        _undoStack.Clear();
                        _redoStack.Clear();
                        selectManga.ImagesPath[0] = newImageAbsolutePaths[0];
                        ImageCanvas.Children.Clear();
                        ImageCanvas.Children.Add(ImageManga);
                        Note.Text = selectManga.Texts[count];

                        string imagePath = selectManga.ImagesPath[count];

                        // 🟢 קורא את הקובץ לבייטים כדי לוודא שלא יישאר נעול
                        byte[] imageBytes = File.ReadAllBytes(imagePath);
                        using (var ms = new MemoryStream(imageBytes))
                        {
                            BitmapImage bmp = new BitmapImage();
                            bmp.BeginInit();
                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                            bmp.StreamSource = ms;   // טוען מהזיכרון, לא ישירות מהקובץ
                            bmp.EndInit();
                            bmp.Freeze();
                            ImageManga.Source = bmp;
                            InitializeDrawingBitmap(bmp);
                        }
                        count = 0;
                        setImageManga();
                        PageEdit.Content = "Page: " + count.ToString();
                        FitImageToScrollViewer();
                        MessageBox.Show("All images have been imported and replaced successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Failed to update the database. The record might not exist.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        messagesEdit.Content = "Database update failed.";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"An error occurred during import: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    messagesEdit.Content = "Error during import.";
                }
            }
        }

        private void ImportTextsFromJson_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga == null)
            {
                MessageBox.Show("Please select a manga first.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // יצירת תיבת דו-שיח לבחירת קובץ
            Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "JSON Files (*.json)|*.json",
                Title = "Select Texts JSON File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    // קריאת כל הטקסטים מהקובץ
                    string jsonString = System.IO.File.ReadAllText(openFileDialog.FileName);
                    List<string> importedTexts = System.Text.Json.JsonSerializer.Deserialize<List<string>>(jsonString);

                    if (importedTexts != null)
                    {
                        // עדכון הטקסטים באובייקט הקיים
                        selectManga.Texts = importedTexts;

                        // עדכון מסד הנתונים
                        bool updated = dbManager.GetCollection().Update(selectManga);

                        if (updated)
                        {
                            MessageBox.Show("Texts imported and updated successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                            // עדכון ה-UI
                            Note.Text = selectManga.Texts[count];
                        }
                        else
                        {
                            MessageBox.Show("Failed to update the database. The record might not exist.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"An error occurred while importing: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ButtonSaveSizeFont_Click(object sender, RoutedEventArgs e)
        {
            double fontSize = 12;
            if (double.TryParse(FontSizeSave.Text, out double parsedSize))
            {
                fontSize = parsedSize;
            }
            Settings1.Default.SizeFontEdit = fontSize;
            Settings1.Default.Save();
            MessageImportSettings.Content = "font size save";
            updeatEdit();
        }

        private void ButtonSaveSizeBrush_Click(object sender, RoutedEventArgs e)
        {
            double fontSize = 12;
            if (double.TryParse(BrushSizeSave.Text, out double parsedSize))
            {
                fontSize = parsedSize;
            }
            Settings1.Default.SizeBrushEdit = fontSize;
            Settings1.Default.Save();
            MessageImportSettings.Content = "Brush size save";
            updeatEdit();
        }

        private void ButtonSaveNameFont_Click(object sender, RoutedEventArgs e)
        {
            // קבלת האובייקט של הפונט שנבחר מה-ComboBox
            var selectedFontFamily = SelectNameFont.SelectedItem as System.Windows.Media.FontFamily;

            // בדיקה שהבחירה אינה ריקה
            if (selectedFontFamily != null)
            {
                // המרת אובייקט הפונט למחרוזת שכוללת את שם הפונט
                string fontName = selectedFontFamily.Source;

                Settings1.Default.FontEdit = fontName;
                Settings1.Default.Save();
                MessageImportSettings.Content = "font name size save";
                updeatEdit();
            }
        }
        private void ButtonSaveSizeNote_Click(object sender, RoutedEventArgs e)
        {
            double fontSize = 16;
            if (double.TryParse(SizeNote.Text, out double parsedSize))
            {
                fontSize = parsedSize;
            }
            Settings1.Default.NoteSIze = fontSize;
            Settings1.Default.Save();
            MessageImportSettings.Content = "Note size save";
            updeatEdit();
        }

        private void ButtonSaveSizeBubble_Click(object sender, RoutedEventArgs e)
        {
            double fontSize = 12;
            if (double.TryParse(SizeBubble.Text, out double parsedSize))
            {
                fontSize = parsedSize;
            }
            Settings1.Default.BubbleSize = fontSize;
            Settings1.Default.Save();
            MessageImportSettings.Content = "Bubble Size save";
            updeatEdit();
        }


        public void ExportSettingsToJson(object sender, RoutedEventArgs e)
        {
            // יצירת אובייקט חלון דיאלוג לשמירת קובץ
            SaveFileDialog saveFileDialog = new SaveFileDialog();

            // הגדרת מאפייני החלון
            saveFileDialog.Filter = "JSON file (*.json)|*.json|All files (*.*)|*.*";
            saveFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            saveFileDialog.FileName = "settings.json";

            // הצגת חלון הדיאלוג ובדיקה אם המשתמש בחר מיקום
            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    // יצירת אובייקט הגדרות חדש מנתוני היישום הנוכחיים
                    AppSettings settingsToExport = new AppSettings
                    {
                        FontEdit = Settings1.Default.FontEdit,
                        SizeFontEdit = Settings1.Default.SizeFontEdit,
                        SizeBrushEdit = Settings1.Default.SizeBrushEdit,
                        NoteSize = Settings1.Default.NoteSIze,
                        BubbleSize = Settings1.Default.BubbleSize
                    };

                    // המרת האובייקט למחרוזת JSON
                    string jsonString = System.Text.Json.JsonSerializer.Serialize(settingsToExport, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    // שמירת הקובץ במיקום שנבחר על ידי המשתמש
                    File.WriteAllText(saveFileDialog.FileName, jsonString);

                    MessageBox.Show("Settings saved successfully!", "Export Settings", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error saving the file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);

                }
            }
        }

        public void ImportSettingsFromJson_Click(object sender, RoutedEventArgs e)
        {
            // יצירת חלון דיאלוג לפתיחת קובץ
            OpenFileDialog openFileDialog = new OpenFileDialog();

            // הגדרת מאפייני החלון
            openFileDialog.Filter = "JSON file (*.json)|*.json|All files (*.*)|*.*";
            openFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            // הצגת החלון ובדיקה אם המשתמש בחר קובץ
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    // קריאת כל הטקסט מהקובץ שנבחר
                    string jsonString = File.ReadAllText(openFileDialog.FileName);

                    // המרת המחרוזת לאובייקט AppSettings
                    AppSettings importedSettings = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(jsonString);

                    // עדכון ההגדרות של היישום מהאובייקט שיובא
                    Settings1.Default.FontEdit = importedSettings.FontEdit;
                    Settings1.Default.SizeFontEdit = importedSettings.SizeFontEdit;
                    Settings1.Default.SizeBrushEdit = importedSettings.SizeBrushEdit;
                    Settings1.Default.NoteSIze = importedSettings.NoteSize;
                    Settings1.Default.BubbleSize = importedSettings.BubbleSize;

                    // שמירת השינויים ביישום
                    Settings1.Default.Save();
                    updeatEdit();
                    MessageBox.Show("Settings imported successfully!", "Import Settings", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error importing the file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        public void ExportAllImages(object sender, RoutedEventArgs e)
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select or Create a folder to export the images to "
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                string exportFolder = dialog.SelectedPath;

                try
                {
                    if (selectManga == null || selectManga.ImagesPath == null || selectManga.ImagesPath.Count == 0)
                    {
                        System.Windows.MessageBox.Show("No images to export.", "Info",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    int exportedCount = 0;
                    foreach (string imagePath in selectManga.ImagesPath)
                    {
                        string fileName = System.IO.Path.GetFileName(imagePath);
                        string destinationPath = System.IO.Path.Combine(exportFolder, fileName);

                        System.IO.File.Copy(imagePath, destinationPath, true);
                        exportedCount++;
                    }

                    System.Windows.MessageBox.Show(
                        $"Successfully exported {exportedCount} images to:\n{exportFolder}",
                        "Export Complete",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show(
                        $"An error occurred while exporting images: {ex.Message}",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

        }

        public void ExportMangaData(object sender, RoutedEventArgs e)
        {
            if (selectManga == null)
            {
                MessageBox.Show("No manga selected.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // בחירת תיקיית יעד
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select or Create a folder to export the manga data to"
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                string exportFolder = dialog.SelectedPath;
                int exportedImagesCount = 0;
                string textFilePath = null;

                try
                {
                    // === ייצוא תמונות ===
                    if (selectManga.ImagesPath != null && selectManga.ImagesPath.Count > 0)
                    {
                        foreach (string imagePath in selectManga.ImagesPath)
                        {
                            string fileName = System.IO.Path.GetFileName(imagePath);
                            string destinationPath = System.IO.Path.Combine(exportFolder, fileName);

                            System.IO.File.Copy(imagePath, destinationPath, true);
                            exportedImagesCount++;
                        }
                    }

                    // === ייצוא טקסטים ל-JSON ===
                    if (selectManga.Texts != null && selectManga.Texts.Count > 0)
                    {
                        string jsonString = System.Text.Json.JsonSerializer.Serialize(selectManga.Texts, new System.Text.Json.JsonSerializerOptions
                        {
                            WriteIndented = true
                        });

                        textFilePath = System.IO.Path.Combine(exportFolder, $"{selectManga.chapter}_texts.json");
                        System.IO.File.WriteAllText(textFilePath, jsonString);
                    }

                    // === סיכום ===
                    if (exportedImagesCount == 0 && textFilePath == null)
                    {
                        MessageBox.Show("No images or texts to export.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        string message = "Export complete:\n";
                        if (exportedImagesCount > 0)
                            message += $"- Exported {exportedImagesCount} images\n   → {exportFolder}\n";
                        if (textFilePath != null)
                            message += $"- Exported texts JSON\n   → {textFilePath}";

                        MessageBox.Show(message, "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"An error occurred while exporting: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void DelectSelectChapter_Click(object sender, RoutedEventArgs e)
        {
            if (selectManga != null)
            {
                dbManager = new DatabaseManager<Manga>();
                dbManager.OpenDatabase(selectionDB, selectionTable);
                var collection = dbManager.GetCollection();

                // נבדוק אם המאנגה באמת קיימת ב־DB
                var dbManga = collection.FindById(selectManga.id);
                if (dbManga == null)
                {
                    MessageBox.Show($"Item with ID={selectManga.id} not found in DB");
                    return;
                }

                // מחיקת התיקייה עם התמונות
                if (selectManga.ImagesPath != null && selectManga.ImagesPath.Count > 0)
                {
                    try
                    {
                        string firstImagePath = selectManga.ImagesPath[0];
                        string folderPath = System.IO.Path.GetDirectoryName(firstImagePath);

                        if (Directory.Exists(folderPath))
                        {
                            Directory.Delete(folderPath, true); // true = מחיקה רקורסיבית
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Couldn't delete image folder: {ex.Message}",
                            "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }

                // מחיקה מה־DB
                bool deleted = collection.Delete(selectManga.id);

                if (deleted)
                {
                    Edit.Visibility = Visibility.Collapsed;
                    Import.Visibility = Visibility.Collapsed;
                    selectManga = null;
                    ListChapter.ItemsSource = null;

                    MessageBox.Show("Chapter deleted successfully (DB + Images Folder)");
                }
                else
                {
                    MessageBox.Show("Failed to delete chapter from DB");
                }
            }
        }

        private void ButtonSaveColorangaScrollViewer_Click(object sender, RoutedEventArgs e)
        {
            if (SavaColorMangaScrollViewer.SelectedColor.HasValue)
            {
                // לוקח את הצבע מ־ColorPicker (System.Windows.Media.Color)
                System.Windows.Media.Color mediaColor = SavaColorMangaScrollViewer.SelectedColor.Value;

                // ממיר ל־System.Drawing.Color בשביל לשמור בהגדרות
                System.Drawing.Color drawColor = System.Drawing.Color.FromArgb(
                    mediaColor.A,
                    mediaColor.R,
                    mediaColor.G,
                    mediaColor.B);

                // שומר בהגדרות
                Settings1.Default.ColorMangaScrollViewer = drawColor;
                Settings1.Default.Save();
                updeatEdit();
                MessageImportSettings.Content = "Color saved successfully!";
            }
            else
            {
                MessageBox.Show("Please select a color first.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        private void ButtonSaveURLWAB_Click(object sender, RoutedEventArgs e)
        {
            if (!String.IsNullOrEmpty(URLWAB.Text))
            {

                // שומר בהגדרות
                Settings1.Default.TranslationWAB = URLWAB.Text;
                Settings1.Default.Save();
                updeatEdit();
                MessageImportSettings.Content = "URL saved successfully!";
            }
            else
            {
                MessageBox.Show("Please enter a URL ", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void ButtonSaveURLWEBVLS_Click(object sender, RoutedEventArgs e)
        {
            if (!String.IsNullOrEmpty(URLWEBVLS.Text))
            {

                // שומר בהגדרות
                Settings1.Default.WEBVLS = URLWEBVLS.Text;
                Settings1.Default.Save();
                EditChapterReversoBrowser.Address = URLWEBVLS.Text;
                MessageImportSettings.Content = "URL saved successfully!";
            }
            else
            {
                MessageBox.Show("Please enter a URL ", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ButtonSaveviewTranslationWAB_Click(object sender, RoutedEventArgs e)
        {
            // שמירת הערך הבוליאני שנבחר ל-viewTranslationWAB בהגדרות Settings1
            if (BoolPicker.SelectedValue != null)
            {
                Settings1.Default.viewTranslationWAB = Convert.ToBoolean(BoolPicker.SelectedValue);
            }

            // שמירת כל ההגדרות
            Settings1.Default.Save();

            // עדכון ממשק
            updeatEdit();
            MessageImportSettings.Content = "URL and settings saved successfully!";
        }

        //
        #region CefSharp Initialization

        private void InitializeCefSharp()
        {
            // אתחול רק אם CefSharp עדיין לא אתחל
            if (!Cef.IsInitialized.GetValueOrDefault())
            {
                var settings = new CefSettings();
                // אפשר להגדיר פה Proxy, CachePath ועוד אם צריך
                Cef.Initialize(settings);
            }
            string url = Settings1.Default.TranslationWAB;

            // קישור הכתובת לדפדפן
            ReversoBrowser.Address = url;

            // טיפול בעת סגירת החלון לשחרור משאבים
            this.Closed += MangaEditor_Closed;
        }

        private void MangaEditor_Closed(object sender, EventArgs e)
        {
            // שחרור משאבים של הדפדפן
            if (ReversoBrowser != null)
            {
                ReversoBrowser.Dispose();
            }
        }




        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Media files|*.mp4;*.mkv;*.avi;*.mp3;*.wav|All files|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _currentFilePath = openFileDialog.FileName;
                VideoView.Visibility = Visibility.Visible;

                _media = new Media(_libVLC, _currentFilePath, FromType.FromPath);
                _mediaPlayer.Play(_media);

                _media.ParsedChanged += (s, args) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        UpdateAudioTracks();
                        UpdateSubtitleTracks();
                    });
                };
            }
        }

        private void Timer_Tick(object sender, System.EventArgs e)
        {
            if (_mediaPlayer.IsPlaying && !_isDraggingSlider && _mediaPlayer.Length > 0)
            {
                PositionSlider.Value = (_mediaPlayer.Time * 100.0) / _mediaPlayer.Length;
            }
        }
        private void VolumeUp()
        {
            if (_mediaPlayer == null) return;

            // העלאת קול ב־10 יחידות, עד 100
            int newVolume = Math.Min(_mediaPlayer.Volume + 10, 100);
            _mediaPlayer.Volume = newVolume;
        }

        private void VolumeDown()
        {
            if (_mediaPlayer == null) return;

            // הורדת קול ב־10 יחידות, עד 0
            int newVolume = Math.Max(_mediaPlayer.Volume - 10, 0);
            _mediaPlayer.Volume = newVolume;
        }

        private void PositionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isDraggingSlider && _mediaPlayer.Length > 0)
            {
                long newTime = (long)(PositionSlider.Value / 100.0 * _mediaPlayer.Length);
                _mediaPlayer.Time = newTime;
            }
        }
        private void SeekForward()
        {
            PositionSlider.Value = Math.Min(100, PositionSlider.Value + 2); // +2%
            SeekToSliderValue();
        }

        private void SeekBackward()
        {
            PositionSlider.Value = Math.Max(0, PositionSlider.Value - 2); // -2%
            SeekToSliderValue();
        }

        private void SeekToSliderValue()
        {
            if (_mediaPlayer.Length > 0)
            {
                long newTime = (long)(PositionSlider.Value / 100.0 * _mediaPlayer.Length);
                _mediaPlayer.Time = newTime;
            }
        }


        private void Thumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            _isDraggingSlider = true;
        }

        private void Thumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            _isDraggingSlider = false;
            if (_mediaPlayer.Length > 0)
            {
                long newTime = (long)(PositionSlider.Value / 100.0 * _mediaPlayer.Length);
                _mediaPlayer.Time = newTime;
            }
        }

        private void Play_Click(object sender, RoutedEventArgs e) => _mediaPlayer.Play();
        private void Pause_Click(object sender, RoutedEventArgs e) => _mediaPlayer.Pause();

        private void AudioTracksCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AudioTracksCombo.SelectedItem is ComboBoxItem item)
            {
                int trackId = (int)item.Tag;
                _mediaPlayer.SetAudioTrack(trackId);
            }
        }

        private void SubtitleTracksCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubtitleTracksCombo.SelectedItem is ComboBoxItem item)
            {
                int trackId = (int)item.Tag;
                _mediaPlayer.SetSpu(trackId);
            }
        }

        private void UpdateAudioTracks()
        {
            AudioTracksCombo.Items.Clear();
            foreach (var track in _mediaPlayer.Media.Tracks)
            {
                if (track.TrackType == TrackType.Audio)
                {
                    AudioTracksCombo.Items.Add(new ComboBoxItem
                    {
                        Content = track.Description ?? $"Audio {track.Id}",
                        Tag = track.Id
                    });
                }
            }
            if (AudioTracksCombo.Items.Count > 0) AudioTracksCombo.SelectedIndex = 0;
        }

        private void UpdateSubtitleTracks()
        {
            SubtitleTracksCombo.Items.Clear();
            foreach (var track in _mediaPlayer.Media.Tracks)
            {
                if (track.TrackType == TrackType.Text)
                {
                    SubtitleTracksCombo.Items.Add(new ComboBoxItem
                    {
                        Content = track.Description ?? $"Subtitle {track.Id}",
                        Tag = track.Id
                    });
                }
            }
            if (SubtitleTracksCombo.Items.Count > 0) SubtitleTracksCombo.SelectedIndex = 0;
        }
        private bool _isFullScreen = false;
        private WindowState _previousWindowState;
        private WindowStyle _previousWindowStyle;

        private void FullScreen_Click(object sender, RoutedEventArgs e)
        {
            if (!_isFullScreen)
            {
                ToggleFullScreen();
            }
            else
            {
                ToggleFullScreen();
            }
        }

        private void VideoContainer_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {

            ToggleFullScreen();

        }

        private void Grid_PreviewKeyDown(object sender, KeyEventArgs e)
        {

        }


        bool isPlaying = false;

        public void TogglePauseAndPlayVideo()
        {
            if (isPlaying)
            {
                _mediaPlayer.Pause();
                isPlaying = false;
            }
            else
            {
                _mediaPlayer.Play();
                isPlaying = true;
            }
        }


        private void ToggleFullScreen()
        {
            if (!_isFullScreen)
            {
                // שמירת מצב החלון הנוכחי לפני המעבר למסך מלא
                _previousWindowState = this.WindowState;
                _previousWindowStyle = this.WindowStyle;

                // הגדרת החלון למסך מלא
                this.WindowStyle = System.Windows.WindowStyle.None;
                this.WindowState = System.Windows.WindowState.Maximized;
                this.Topmost = true;

                // הסתרת פקדי הממשק
                ControlsPanel.Visibility = System.Windows.Visibility.Collapsed;
                PositionSlider.Visibility = System.Windows.Visibility.Collapsed;

                // מתיחת הקונטיינר
                VideoContainer.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                VideoContainer.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
                VideoContainer.Margin = new System.Windows.Thickness(0);

                // מתיחת הווידאו עצמו
                VideoView.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                VideoView.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
                VideoView.Margin = new System.Windows.Thickness(0);

                _isFullScreen = true;
            }
            else
            {
                // החזרת החלון למצב הרגיל
                this.WindowStyle = _previousWindowStyle;
                this.WindowState = _previousWindowState;
                this.Topmost = false;

                // הצגת פקדי הממשק חזרה
                ControlsPanel.Visibility = System.Windows.Visibility.Visible;
                PositionSlider.Visibility = System.Windows.Visibility.Visible;

                // החזרת הקונטיינר
                VideoContainer.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                VideoContainer.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
                VideoContainer.Margin = new System.Windows.Thickness(0);

                // החזרת הווידאו עצמו
                VideoView.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                VideoView.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
                VideoView.Margin = new System.Windows.Thickness(0);

                _isFullScreen = false;
            }
        }



        #endregion


    }

}


