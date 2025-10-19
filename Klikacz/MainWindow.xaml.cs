using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Timers;
using System.Windows.Threading;
using System.Threading;

using Microsoft.Win32;
using System.IO;
using System.Text.RegularExpressions;
using PInvoke;
using System.Diagnostics;

namespace Klikacz
{

    public partial class MainWindow : Window
    {
        [DllImport("user32.dll")]
        public static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);
        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out LPPOINT lpPoint);
        [DllImport("user32.dll")]
        private static extern void mouse_event(int a, int b, int c, int d, int e);
        [DllImport("user32.dll")]
        private static extern void keybd_event(int bVK, int bScan, int dwFlags, int dwExtraInfo);


        private List<object> click_list = new List<object>();

#region INPUT

        public void ClickMouseButton(int x, int y, MouseButton mb )
        {
            SetCursorPos(x, y);
            if (radioButton1.IsChecked==true)
            {
                     Input[] mouseInput = new Input[2];
                     mouseInput[0].type = (int)InputType.INPUT_MOUSE;
                     mouseInput[0].mi.dx = 0;
                     mouseInput[0].mi.dy = 0;
                     mouseInput[0].mi.mouseData = 0;
                     mouseInput[1] = mouseInput[0];

                     mouseInput[0].mi.dwFlags = (int)MouseEventFlag.ABSOLUTE | ((mb == (int)MouseButton.Left) ? (int)MouseEventFlag.LEFTDOWN : (int)MouseEventFlag.RIGHTDOWN);
                     mouseInput[1].mi.dwFlags = (int)MouseEventFlag.ABSOLUTE | ((mb == (int)MouseButton.Left) ? (int)MouseEventFlag.LEFTUP : (int)MouseEventFlag.RIGHTUP);

                     SendInput(2, mouseInput, Marshal.SizeOf(new Input()));
            }
            else
            {
                mouse_event((mb == (int)MouseButton.Left) ? (int)MouseEventFlag.LEFTDOWN : (int)MouseEventFlag.RIGHTDOWN, 0, 0, 0, 0);
                mouse_event((mb == (int)MouseButton.Left) ? (int)MouseEventFlag.LEFTUP : (int)MouseEventFlag.RIGHTUP, 0, 0, 0, 0);
            }
        }

        public void SendKey(int vkCode, int flag)
        {

            bool ShiftDown = ((flag & 0x1)>0);
            bool CtrlDown = ((flag & 0x2)>0);
            bool CapsLockDown = ((flag & 0x4)>0);
            bool AltDown = ((flag & 0x8)>0);

            if (radioButton1.IsChecked == true)
            {
                Input[] keyboardInput = new Input[1];
                keyboardInput[0].type = (int)InputType.INPUT_KEYBOARD;

                keyboardInput[0].ki.dwFlags = (int)KeyboardEventFlag.KEYDOWN;
                if (ShiftDown) { keyboardInput[0].ki.wVk = (short)0xA0; SendInput(1, keyboardInput, Marshal.SizeOf(new Input())); }
                if (CtrlDown) { keyboardInput[0].ki.wVk = (short)0xA2; SendInput(1, keyboardInput, Marshal.SizeOf(new Input())); }
                if (AltDown) { keyboardInput[0].ki.wVk = (short)0xA4; SendInput(1, keyboardInput, Marshal.SizeOf(new Input())); }

                keyboardInput[0].ki.wVk = (short)vkCode;
                keyboardInput[0].ki.dwFlags = (int)KeyboardEventFlag.KEYDOWN;
                SendInput(1, keyboardInput, Marshal.SizeOf(new Input()));
                
                keyboardInput[0].ki.dwFlags = (int)KeyboardEventFlag.KEYUP;
                SendInput(1, keyboardInput, Marshal.SizeOf(new Input()));

                keyboardInput[0].ki.dwFlags = (int)KeyboardEventFlag.KEYUP;
                if (ShiftDown) { keyboardInput[0].ki.wVk = (short)0xA0; SendInput(1, keyboardInput, Marshal.SizeOf(new Input())); }
                if (CtrlDown) { keyboardInput[0].ki.wVk = (short)0xA2; SendInput(1, keyboardInput, Marshal.SizeOf(new Input())); }
                if (AltDown) { keyboardInput[0].ki.wVk = (short)0xA4; SendInput(1, keyboardInput, Marshal.SizeOf(new Input())); }
                
            }
            else
            {
                if (ShiftDown) keybd_event(0xA0, 0, (int)KeyboardEventFlag.KEYDOWN, 0);
                if (CtrlDown) keybd_event(0xA2, 0, (int)KeyboardEventFlag.KEYDOWN, 0);
                if (AltDown) keybd_event(0xA4, 0,  (int)KeyboardEventFlag.KEYDOWN, 0);

                keybd_event(vkCode, 0, (int)KeyboardEventFlag.KEYDOWN, 0);
                keybd_event(vkCode, 0, (int)KeyboardEventFlag.KEYUP, 0);

                if (ShiftDown) keybd_event(0xA0, 0, (int)KeyboardEventFlag.KEYUP, 0);
                if (CtrlDown) keybd_event(0xA2, 0,  (int)KeyboardEventFlag.KEYUP, 0);
                if (AltDown) keybd_event(0xA4, 0, (int)KeyboardEventFlag.KEYUP, 0);
            }
        }

        #endregion

        System.Timers.Timer t1 = new System.Timers.Timer(100);

        DispatcherTimer dt1 = new DispatcherTimer(DispatcherPriority.Send);
        
        int repeat_count = 0;
        //static List<string> komendy = new List<string>();
        static List<object> komendy = new List<object>();

        bool CatchEventsFlag = false;

        [StructLayout(LayoutKind.Sequential)]
        public struct LPPOINT
        {
            public int X;
            public int Y;
            public LPPOINT(int x, int y)
            {
                this.X = x;
                this.Y = y;
            }
        }

        private KeyboardHook keyboardHook;
        private MouseHook mouseHook;

        public MainWindow()
        {
            InitializeComponent();

            t1.Elapsed += new ElapsedEventHandler(t1_Elapsed);
            t1.Start();

            dt1.Tick += new EventHandler(dt1_Tick);

            radioButton1.IsChecked = Properties.Settings.Default.Mode;
            radioButton2.IsChecked = !Properties.Settings.Default.Mode;

            for (int i = 1; i < 13; i++)
            {
                comboBox1.Items.Add(string.Format("F{0}", i));
                comboBox2.Items.Add(string.Format("F{0}", i));
                comboBox3.Items.Add(string.Format("F{0}", i));
                comboBox4.Items.Add(string.Format("F{0}", i));
                comboBox5.Items.Add(string.Format("F{0}", i));
            }
                                    
            comboBox1.SelectedItem = string.Format("F{0}", Properties.Settings.Default.Key1.ToString());
            comboBox2.SelectedItem = string.Format("F{0}", Properties.Settings.Default.Key2.ToString());
            comboBox3.SelectedItem = string.Format("F{0}", Properties.Settings.Default.Key3.ToString());
            comboBox4.SelectedItem = string.Format("F{0}", Properties.Settings.Default.Key4.ToString());
            comboBox5.SelectedItem = string.Format("F{0}", Properties.Settings.Default.Key5.ToString());

            CO1.Text = Properties.Settings.Default.CzestOdtw1.ToString();
            CO2.Text = Properties.Settings.Default.CzestOdtw2.ToString();

            CK1.Text = Properties.Settings.Default.CzestKlik1.ToString();
            CK2.Text = Properties.Settings.Default.CzestKlik2.ToString();

            IO1.Text = Properties.Settings.Default.IloscOdtw1.ToString();
            IO2.Text = Properties.Settings.Default.IloscOdtw2.ToString();

            OP1.Text = Properties.Settings.Default.Opoznienie1.ToString();
            OP2.Text = Properties.Settings.Default.Opoznienie2.ToString();
            
            keyboardHook = new KeyboardHook
            {
                OnKeyUp = (key) =>
                {
                    if (flagPlaying && !(key >= VKeys.F1 && key <= VKeys.F12))
                        return;

                    click_list.Add(new KeyClick() { keyCode = key }); //-1 not used
                    Debug.WriteLine($"Key {key}, {0}, {-1}");
                }
            };

            mouseHook = new MouseHook
            {
                OnMouseClick = (key, x, y) =>
                {
                    if (flagPlaying)
                        return;

                    click_list.Add(new Click() { x = x, y = y, isLeft = key == VKeys.LBUTTON });
                    Debug.WriteLine($"Mouse click {key}, {x}, {y}");
                }
            };
        }

        static bool flagCK = false, flagCO = false;
        static bool flagPlaying = false;

        void dt1_Tick(object sender, EventArgs e)
        {
            try
            {
                if (repeat_count > 0)
                {
                    repeat_count--;
                    textBox2.AppendText(string.Format("Pozostało odtworzeń {0}\r\n", repeat_count));
                    int.TryParse(CO1.Text, out int _CO1);
                    int.TryParse(CO2.Text, out int _CO2);
                    int.TryParse(CK1.Text, out int _CK1);
                    int.TryParse(CK2.Text, out int _CK2);

                    foreach (string command in komendy)
                    {
                        Regex r = new Regex("^(?<K>.):(?<A>[-]{0,1}\\d{1,}),(?<B>[-]{0,1}\\d{1,})$");
                        var match = r.Match(command);
                        if (match.Success)
                        {
                            int.TryParse(match.Groups[2].Value, out int x);
                            int.TryParse(match.Groups[3].Value, out int y);

                            switch (match.Groups[1].Value)
                            {
                                case "L":
                                case "R":
                                    {
                                        ClickMouseButton(x, y, (match.Groups[1].Value == "L") ? MouseButton.Left : MouseButton.Right);
                                        break;
                                    }
                                case "O":
                                    {
                                        if (x > y)
                                        {
                                            textBox2.AppendText(string.Format("Minimalna wartość opóźnienia {0} jest większa od wartości maksymalnej {1}.\r\nPrzyjmuje wartość {2}.\r\n\r\n", x, y, x));
                                            Thread.Sleep(new Random().Next(x, x));
                                        }
                                        else
                                        {
                                            Thread.Sleep(new Random().Next(x, y));
                                        }
                                        break;
                                    }
                                case "K":
                                    {
                                        SendKey(x, y);
                                        break;
                                    }
                                default:
                                    break;
                            }

                        }
                        else
                        {
                            textBox2.AppendText(string.Format("Komenda {0} - jest nie prawidłowa\r\n", command));
                        }

                        if (_CK1 > _CK2)
                        {
                            if (flagCK == false) { textBox2.AppendText(string.Format("Minimalna wartość częstotliwości kliknięć {0} jest większa od wartości maksymalnej {1}.\r\nPrzyjmuje wartość {2}.\r\n\r\n", _CK1, _CK2, _CK1)); flagCK = true; }
                            Thread.Sleep(new Random().Next(_CK1, _CK1));
                        }
                        else
                        {
                            Thread.Sleep(new Random().Next(_CK1, _CK2));
                        }
                    }

                    if (repeat_count > 0)
                    {
                        if (_CO1 > _CO2)
                        {
                            if (flagCO == false) { textBox2.AppendText($"Minimalna wartość częstotliwości odtwarzania {_CO1} jest większa od wartości maksymalnej {_CO2}.\r\nPrzyjmuje wartość {_CO1}.\r\n\r\n"); flagCO = true; }
                            dt1.Interval = new TimeSpan(0, 0, 0, 0, new Random().Next(_CO1, _CO1));
                        }
                        else
                        {
                            dt1.Interval = new TimeSpan(0, 0, 0, 0, new Random().Next(_CO1, _CO2));
                        }
                    }
                    else
                    {
                        textBox2.AppendText("Zakończono.\r\n");
                        flagPlaying = false;
                        dt1.Stop();
                    }
                }

                flagCO = false;
                flagCK = false;
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        void t1_Elapsed(object sender, ElapsedEventArgs e)
        {
            lock (click_list)
            {
                var arr = click_list.ToArray();
                Dispatcher.Invoke(new Action(() =>
                {
                    foreach (var x in arr)
                    {
                        OnEvent(x);
                    }
                }));

                Dispatcher.Invoke(new Action(() =>
                {
                    LPPOINT mousePOS = new LPPOINT();
                    if (GetCursorPos(out mousePOS))
                        MausePosS.Text = $"{mousePOS.X},{mousePOS.Y}";

                    textBox1.Text = "";
                    foreach (string command in komendy)
                    {
                        textBox1.AppendText(command + "\r\n");
                    }
                    while ((textBox1.Text.Length - 1 >= 0) && (textBox1.Text[textBox1.Text.Length - 1] == '\n' || textBox1.Text[textBox1.Text.Length - 1] == '\r'))
                    {
                        textBox1.Text = textBox1.Text.Remove(textBox1.Text.Length - 2);
                    }

                    rectangle1.Fill = CatchEventsFlag ? (Brushes.Green) : (Brushes.Red);
                    label1.Content = CatchEventsFlag ? ("Nagrywanie włączone.") : ("Nagrywanie wyłączone.");
                }));

                click_list.Clear();
            }
        }

        enum Type
        {
            Key,
            LClick,
            RClick
        }

        private void OnEvent(object obj)//int x_arg, int y_arg, Type type)
        {
            if (obj is Click && CatchEventsFlag)
            {
                komendy.Add($"{((obj as Click).isLeft ? "L" : "R")}:{(obj as Click).x},{(obj as Click).y}");
            }

            if (obj is KeyClick)
            {
                var kc = obj as KeyClick;

                if (kc.keyCode >= VKeys.F1 && kc.keyCode <= VKeys.F12)
                {
                    if ((int)kc.keyCode == (int)0x70 + Properties.Settings.Default.Key1 - 1) // start record hotkey
                    {
                        CatchEventsFlag = true;
                    }
                    if ((int)kc.keyCode == (int)0x70 + Properties.Settings.Default.Key2 - 1) // end record hotkey
                    {
                        CatchEventsFlag = false;
                    }
                    if ((int)kc.keyCode == (int)0x70 + Properties.Settings.Default.Key3 - 1) // start play hotkey
                    {
                        CatchEventsFlag = false;
                        if (!flagPlaying)
                        {
                            int.TryParse(CO1.Text, out int _CO1);
                            int.TryParse(CO2.Text, out int _CO2);
                            int.TryParse(IO1.Text, out int _IO1);
                            int.TryParse(IO2.Text, out int _IO2);
                            if (_IO1 > _IO2)
                            {
                                textBox2.AppendText(string.Format("Minimalna wartość ilości powtórzeń {0} jest większa od wartości maksymalnej {1}.\r\nPrzyjmuje wartość {2}.\r\n\r\n", _IO1, _IO2, _IO1));
                                repeat_count = new Random().Next(_IO1, _IO1);
                            }
                            else
                            {
                                repeat_count = new Random().Next(_IO1, _IO2);
                            }

                            flagPlaying = true;
                            dt1.Interval = new TimeSpan(0);
                            dt1.Start();
                        }
                    }
                    if ((int)kc.keyCode == (int)0x70 + Properties.Settings.Default.Key4 - 1) // end play hotkey
                    {
                        flagPlaying = false;
                        CatchEventsFlag = false;
                        repeat_count = 0;
                        dt1.Stop();
                        textBox2.AppendText("Zakończono na życzenie.\r\n");
                    }
                    if ((int)kc.keyCode == (int)0x70 + Properties.Settings.Default.Key5 - 1) // delay hotkey
                    {
                        int.TryParse(OP1.Text, out int _OP1);
                        int.TryParse(OP2.Text, out int _OP2);

                        if (_OP1 > _OP2)
                        {
                            textBox2.AppendText($"Minimalna wartość opóźnienia {_OP1} jest większa od wartości maksymalnej {_OP2}.\r\nPrzyjmuje wartość {_OP1}.\r\n\r\n");
                            komendy.Add($"O:{_OP1},{_OP1}");
                        }
                        else
                        {
                            komendy.Add($"O:{_OP1},{_OP2}");
                        }
                    }
                }
                else if(CatchEventsFlag)
                {
                    komendy.Add($"K:{(int)(obj as KeyClick).keyCode},{0}");
                }
            }
        }

        protected override void OnClosed(EventArgs e) => base.OnClosed(e);

        private void loadScriptButton(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog1 = new OpenFileDialog
            {
                InitialDirectory = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
                Filter = "Script (.script)|*.script"
            };
            bool? loadbool = openFileDialog1.ShowDialog();
            if (loadbool==true)
            {
                Stream filestream = openFileDialog1.OpenFile();
                komendy.Clear();
                StreamReader sr = new StreamReader(filestream);
                textBox1.Text = "";
                string line;
                while((line=sr.ReadLine()) != null)
                {
                    Regex r = new Regex("^(?<K>.):(?<A>[-]{0,1}\\d{1,}),(?<B>[-]{0,1}\\d{1,})$");
                    var match = r.Match(line);
                    if (match.Success)
                    {
                        int.TryParse(match.Groups[2].Value, out int x);
                        int.TryParse(match.Groups[3].Value, out int y);
                        char.TryParse(match.Groups[1].Value, out char z);

                        komendy.Add(string.Format("{0}:{1},{2}", z, x, y));
                    }
                }
                filestream.Close();
            }
            
        }

        private void saveScriptButton(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveFileDialog1 = new SaveFileDialog
            {
                InitialDirectory = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
                Filter = "Script (.script)|*.script"
            };
            bool? savebool = saveFileDialog1.ShowDialog();
            if(savebool==true)
            {
                try
                {
                    FileStream stream = File.Create(saveFileDialog1.FileName);
                    StreamWriter sw = new StreamWriter(stream);
                    foreach (string command in komendy)
                    {
                        sw.WriteLine(command);
                    }
                    sw.Close();
                    stream.Close();
                }
                catch { MessageBox.Show("Nie można zapisać pliku");  }
            }
        }

        private void radioButton_Mode(object sender, RoutedEventArgs e)
        {
            Properties.Settings.Default.Mode = radioButton1.IsChecked == true;
            Properties.Settings.Default.Save();
        }

        private string FirstFreeHotkey()
        {
            var selectedHotkeys = new List<string>()
            {
                (string)comboBox1.SelectedItem, (string)comboBox2.SelectedItem, (string)comboBox3.SelectedItem, (string)comboBox4.SelectedItem, (string)comboBox5.SelectedItem
            };

            for (int i = 1; i < 13; i++)
            {
                string format = $"F{i}";

                if (!selectedHotkeys.Contains(format))
                {
                    return format;
                }
            }

            return "F1";
        }

        private int FKeyStrinToInt(string value)
        {
            int.TryParse(value.Remove(0, 1), out int v);
            return v;
        }

        bool offselflag = false;

        private void Hotkey1SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!offselflag)
            {
                bool ispicked =
                ((comboBox2.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox3.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox4.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox5.Text == (sender as ComboBox).SelectedItem as string));
                if (!ispicked)
                {
                    Properties.Settings.Default.Key1 = FKeyStrinToInt(((sender as ComboBox).SelectedItem as string)); 
                    Properties.Settings.Default.Save();    
                }
                else
                {
                    MessageBox.Show("Wybrano już taki klawisz, spróbuj wybrać inny.");
                    Application.Current.Dispatcher.BeginInvoke(
                     new Action(() =>
                     {
                         string firstfree = FirstFreeHotkey();
                         (sender as ComboBox).SelectedItem = firstfree;
                         Properties.Settings.Default.Key1 = FKeyStrinToInt(firstfree);
                         Properties.Settings.Default.Save(); 

                     }),
                     DispatcherPriority.ContextIdle,
                     null);
                }
            }
        }

        private void Hotkey2SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!offselflag)
            {
                bool ispicked =
                ((comboBox1.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox3.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox4.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox5.Text == (sender as ComboBox).SelectedItem as string));
                if (!ispicked)
                {
                    Properties.Settings.Default.Key2 = FKeyStrinToInt(((sender as ComboBox).SelectedItem as string));
                    Properties.Settings.Default.Save(); 
                }
                else
                {
                    MessageBox.Show("Wybrano już taki klawisz, spróbuj wybrać inny.");
                    Application.Current.Dispatcher.BeginInvoke(
                     new Action(() =>
                     {
                         string firstfree = FirstFreeHotkey();
                         (sender as ComboBox).SelectedItem = firstfree;
                         Properties.Settings.Default.Key2 = FKeyStrinToInt(firstfree);
                         Properties.Settings.Default.Save(); 
                     }),
                     DispatcherPriority.ContextIdle,
                     null);
                }
            }
        }
        private void Hotkey3SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!offselflag)
            {
                bool ispicked =
                ((comboBox1.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox2.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox4.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox5.Text == (sender as ComboBox).SelectedItem as string));
                if (!ispicked)
                {
                    Properties.Settings.Default.Key3 = FKeyStrinToInt(((sender as ComboBox).SelectedItem as string));
                    Properties.Settings.Default.Save(); 
                }
                else
                {
                    MessageBox.Show("Wybrano już taki klawisz, spróbuj wybrać inny.");
                    Application.Current.Dispatcher.BeginInvoke(
                     new Action(() =>
                     {
                         string firstfree = FirstFreeHotkey();
                         (sender as ComboBox).SelectedItem = firstfree;
                         Properties.Settings.Default.Key3 = FKeyStrinToInt(firstfree);
                         Properties.Settings.Default.Save(); 
                     }),
                     DispatcherPriority.ContextIdle,
                     null);
                }
            }
        }
        private void Hotkey4SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!offselflag)
            {
                bool ispicked =
                ((comboBox1.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox2.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox3.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox5.Text == (sender as ComboBox).SelectedItem as string));
                if (!ispicked)
                {
                    Properties.Settings.Default.Key4 = FKeyStrinToInt(((sender as ComboBox).SelectedItem as string));
                    Properties.Settings.Default.Save(); 
                }
                else
                {
                    MessageBox.Show("Wybrano już taki klawisz, spróbuj wybrać inny.");
                    Application.Current.Dispatcher.BeginInvoke(
                     new Action(() =>
                     {
                         string firstfree = FirstFreeHotkey();
                         (sender as ComboBox).SelectedItem = firstfree;
                         Properties.Settings.Default.Key4 = FKeyStrinToInt(firstfree);
                         Properties.Settings.Default.Save(); 
                     }),
                     DispatcherPriority.ContextIdle,
                     null);
                }
            }
        }
        private void Hotkey5SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!offselflag)
            {
                bool ispicked =
                ((comboBox1.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox2.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox3.Text == (sender as ComboBox).SelectedItem as string) ||
                (comboBox4.Text == (sender as ComboBox).SelectedItem as string));
                if (!ispicked)
                {
                    Properties.Settings.Default.Key5 = FKeyStrinToInt(((sender as ComboBox).SelectedItem as string));
                    Properties.Settings.Default.Save(); 
                }
                else
                {
                    MessageBox.Show("Wybrano już taki klawisz, spróbuj wybrać inny.");
                    Application.Current.Dispatcher.BeginInvoke(
                     new Action(() =>
                     {
                         string firstfree = FirstFreeHotkey();
                         (sender as ComboBox).SelectedItem = firstfree;
                         Properties.Settings.Default.Key5 = FKeyStrinToInt(firstfree);
                         Properties.Settings.Default.Save(); 
                     }),
                     DispatcherPriority.ContextIdle,
                     null);
                }
            }
        }

        private void TB_LostFocus(object sender, RoutedEventArgs e)
        {
            if( CO1!=null && CO2!=null && 
                CK1!=null && CK2!=null &&
                IO1!=null && IO2!=null &&
                OP1!=null && OP2!=null )
            {
                int.TryParse(CO1.Text, out int _CO1);
                int.TryParse(CO2.Text, out int _CO2);
                Properties.Settings.Default.CzestOdtw1 = _CO1;
                Properties.Settings.Default.CzestOdtw2 = _CO2;

                int.TryParse(CK1.Text, out int _CK1);
                int.TryParse(CK2.Text, out int _CK2);
                Properties.Settings.Default.CzestKlik1 = _CK1;
                Properties.Settings.Default.CzestKlik2 = _CK2;

                int.TryParse(IO1.Text, out int _IO1);
                int.TryParse(IO2.Text, out int _IO2); 
                Properties.Settings.Default.IloscOdtw1 = _IO1;
                Properties.Settings.Default.IloscOdtw2 = _IO2;

                int.TryParse(OP1.Text, out int _OP1);
                int.TryParse(OP2.Text, out int _OP2); 
                Properties.Settings.Default.Opoznienie1 = _OP1;
                Properties.Settings.Default.Opoznienie2 = _OP2;

                Properties.Settings.Default.Save();
            }
        }

        private void clearClicks(object sender, RoutedEventArgs e)
        {
            komendy.Clear();
            textBox1.Clear();
        }

        private void clearLog(object sender, RoutedEventArgs e) => textBox2.Clear();

        private void button3_Click(object sender, RoutedEventArgs e)
        {
            Properties.Settings.Default.Reset();
            Properties.Settings.Default.Save();

            radioButton1.IsChecked = Properties.Settings.Default.Mode;
            radioButton2.IsChecked = !radioButton1.IsChecked;

            offselflag = true;
            comboBox1.SelectedItem = $"F{Properties.Settings.Default.Key1.ToString()}";
            comboBox2.SelectedItem = $"F{Properties.Settings.Default.Key2.ToString()}";
            comboBox3.SelectedItem = $"F{Properties.Settings.Default.Key3.ToString()}";
            comboBox4.SelectedItem = $"F{Properties.Settings.Default.Key4.ToString()}";
            comboBox5.SelectedItem = $"F{Properties.Settings.Default.Key5.ToString()}";
            offselflag = false;

            CO1.Text = Properties.Settings.Default.CzestOdtw1.ToString();
            CO2.Text = Properties.Settings.Default.CzestOdtw2.ToString();

            CK1.Text = Properties.Settings.Default.CzestKlik1.ToString();
            CK2.Text = Properties.Settings.Default.CzestKlik2.ToString();

            IO1.Text = Properties.Settings.Default.IloscOdtw1.ToString();
            IO2.Text = Properties.Settings.Default.IloscOdtw2.ToString();

            OP1.Text = Properties.Settings.Default.Opoznienie1.ToString();
            OP2.Text = Properties.Settings.Default.Opoznienie2.ToString();

        }

        private void tip_MouseLeave(object sender, MouseEventArgs e)
        {
            rectangle2.Visibility = Visibility.Hidden;
            label2.Visibility = Visibility.Hidden;
        }


        private void comboBox5_MouseMove(object sender, MouseEventArgs e)
        {
            LPPOINT mpos;
            GetCursorPos(out mpos);
            Point point = this.PointFromScreen(new Point(mpos.X, mpos.Y));

            label2.Content = "Pozwala dodać osobne opóźnienie.";
            rectangle2.Width = 200;
            rectangle2.Height = 30;
            label2.Width = rectangle2.Width;
            rectangle2.Margin = new Thickness(point.X, point.Y, 0, 0);
            label2.Margin = new Thickness(point.X, point.Y, 0, 0);

            rectangle2.Visibility = Visibility.Visible;
            label2.Visibility = Visibility.Visible;
        }

        private void comboBox4_MouseMove(object sender, MouseEventArgs e)
        {
            GetCursorPos(out LPPOINT mpos);
            Point point = this.PointFromScreen(new Point(mpos.X, mpos.Y));


            label2.Content = "Opcja aktualnie wyłączona.";
            rectangle2.Width = 155;
            rectangle2.Height = 30;
            label2.Width = rectangle2.Width;
            rectangle2.Margin = new Thickness(point.X, point.Y, 0, 0);
            label2.Margin = new Thickness(point.X, point.Y, 0, 0);

            rectangle2.Visibility = Visibility.Visible;
            label2.Visibility = Visibility.Visible;
        }

        private void comboBox3_MouseMove(object sender, MouseEventArgs e)
        {
            GetCursorPos(out LPPOINT mpos);
            Point point = this.PointFromScreen(new Point(mpos.X, mpos.Y));

            label2.Content = "Rozpoczyna odtwarzanie skryptu.";
            rectangle2.Width = 190;
            rectangle2.Height = 30;
            label2.Width = rectangle2.Width;
            rectangle2.Margin = new Thickness(point.X, point.Y, 0, 0);
            label2.Margin = new Thickness(point.X, point.Y, 0, 0);

            rectangle2.Visibility = Visibility.Visible;
            label2.Visibility = Visibility.Visible;
        }

        private void comboBox2_MouseMove(object sender, MouseEventArgs e)
        {
            GetCursorPos(out LPPOINT mpos);
            Point point = this.PointFromScreen(new Point(mpos.X, mpos.Y));

            label2.Content = "Kończy nagrywanie.";
            rectangle2.Width = 115;
            rectangle2.Height = 30;
            label2.Width = rectangle2.Width;
            rectangle2.Margin = new Thickness(point.X, point.Y, 0, 0);
            label2.Margin = new Thickness(point.X, point.Y, 0, 0);

            rectangle2.Visibility = Visibility.Visible;
            label2.Visibility = Visibility.Visible;
        }

        private void comboBox1_MouseMove(object sender, MouseEventArgs e)
        {
            GetCursorPos(out LPPOINT mpos);
            Point point = this.PointFromScreen(new Point(mpos.X, mpos.Y));

            label2.Content = "Rozpoczyna nagrywanie klawiszy.";
            rectangle2.Width = 195;
            rectangle2.Height = 30;
            label2.Width = rectangle2.Width;
            rectangle2.Margin = new Thickness(point.X, point.Y, 0, 0);
            label2.Margin = new Thickness(point.X, point.Y, 0, 0);

            rectangle2.Visibility = Visibility.Visible;
            label2.Visibility = Visibility.Visible;
        }
    }
}
