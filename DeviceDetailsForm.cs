using System.Diagnostics;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace poc_ble_stress_test
{
    public partial class DeviceDetailsForm : Form
    {
        private ComboBox cmbServices;
        private ComboBox cmbCharacteristics;
        private Label lblDevice;
        private Label lblServices;
        private Label lblCharacteristics;
        private Label lblConnectionStatus;
        private TextBox txtCharacteristicDetails;
        private ComboBox cmbInterval;
        private Label lblInterval;
        private Button btnTest;
        private Button btnDisconnect;
        private Label lblTestStatus;
        private Dictionary<Guid, GattDeviceService> services;
        private Dictionary<Guid, GattCharacteristic> currentCharacteristics;
        private System.Threading.CancellationTokenSource? testCts;
        private Random random;
        private int writeCount;
        private long totalBytesWritten;
        private DateTime testStartTime;
        private bool isTestRunning;
        private bool isWriting;
        private GattCharacteristic? activeTestCharacteristic;

        public DeviceDetailsForm(string deviceName, BluetoothConnectionStatus connectionStatus, IReadOnlyList<GattDeviceService> gattServices)
        {
            InitializeComponent();
            services = new Dictionary<Guid, GattDeviceService>();
            currentCharacteristics = new Dictionary<Guid, GattCharacteristic>();
            random = new Random();
            writeCount = 0;
            isTestRunning = false;

            lblDevice.Text = $"Device: {deviceName}";
            lblConnectionStatus.Text = $"Status: {connectionStatus}";

            foreach (var service in gattServices)
            {
                services[service.Uuid] = service;
                cmbServices.Items.Add(service.Uuid.ToString());
            }

            if (cmbServices.Items.Count > 0)
            {
                cmbServices.SelectedIndex = 0;
            }

            for (int i = 1; i <= 1000; i++)
            {
                cmbInterval.Items.Add(i);
            }
            cmbInterval.SelectedIndex = 99;
        }

        private void InitializeComponent()
        {
            this.lblDevice = new Label();
            this.lblConnectionStatus = new Label();
            this.lblServices = new Label();
            this.cmbServices = new ComboBox();
            this.lblCharacteristics = new Label();
            this.cmbCharacteristics = new ComboBox();
            this.txtCharacteristicDetails = new TextBox();
            this.lblInterval = new Label();
            this.cmbInterval = new ComboBox();
            this.btnTest = new Button();
            this.btnDisconnect = new Button();
            this.lblTestStatus = new Label();

            this.SuspendLayout();

            // lblDevice
            this.lblDevice.AutoSize = true;
            this.lblDevice.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.lblDevice.Location = new Point(12, 12);
            this.lblDevice.Name = "lblDevice";
            this.lblDevice.Size = new Size(100, 19);
            this.lblDevice.Text = "Device:";

            // lblConnectionStatus
            this.lblConnectionStatus.AutoSize = true;
            this.lblConnectionStatus.Location = new Point(12, 40);
            this.lblConnectionStatus.Name = "lblConnectionStatus";
            this.lblConnectionStatus.Size = new Size(100, 15);
            this.lblConnectionStatus.Text = "Status:";

            // lblServices
            this.lblServices.AutoSize = true;
            this.lblServices.Location = new Point(12, 70);
            this.lblServices.Name = "lblServices";
            this.lblServices.Size = new Size(52, 15);
            this.lblServices.Text = "Service:";

            // cmbServices
            this.cmbServices.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.cmbServices.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbServices.FormattingEnabled = true;
            this.cmbServices.Location = new Point(12, 88);
            this.cmbServices.Name = "cmbServices";
            this.cmbServices.Size = new Size(760, 23);
            this.cmbServices.SelectedIndexChanged += cmbServices_SelectedIndexChanged;

            // lblCharacteristics
            this.lblCharacteristics.AutoSize = true;
            this.lblCharacteristics.Location = new Point(12, 125);
            this.lblCharacteristics.Name = "lblCharacteristics";
            this.lblCharacteristics.Size = new Size(83, 15);
            this.lblCharacteristics.Text = "Characteristic:";

            // cmbCharacteristics
            this.cmbCharacteristics.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.cmbCharacteristics.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbCharacteristics.FormattingEnabled = true;
            this.cmbCharacteristics.Location = new Point(12, 143);
            this.cmbCharacteristics.Name = "cmbCharacteristics";
            this.cmbCharacteristics.Size = new Size(760, 23);
            this.cmbCharacteristics.SelectedIndexChanged += cmbCharacteristics_SelectedIndexChanged;

            // txtCharacteristicDetails
            this.txtCharacteristicDetails.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.txtCharacteristicDetails.Font = new Font("Consolas", 9F);
            this.txtCharacteristicDetails.Location = new Point(12, 180);
            this.txtCharacteristicDetails.Multiline = true;
            this.txtCharacteristicDetails.Name = "txtCharacteristicDetails";
            this.txtCharacteristicDetails.ReadOnly = true;
            this.txtCharacteristicDetails.ScrollBars = ScrollBars.Both;
            this.txtCharacteristicDetails.Size = new Size(760, 150);
            this.txtCharacteristicDetails.Text = "";

            // lblInterval
            this.lblInterval.AutoSize = true;
            this.lblInterval.Location = new Point(12, 345);
            this.lblInterval.Name = "lblInterval";
            this.lblInterval.Size = new Size(110, 15);
            this.lblInterval.Text = "Interval (ms):";

            // cmbInterval
            this.cmbInterval.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbInterval.FormattingEnabled = true;
            this.cmbInterval.Location = new Point(128, 342);
            this.cmbInterval.Name = "cmbInterval";
            this.cmbInterval.Size = new Size(100, 23);
            this.cmbInterval.Enabled = true;

            // btnTest
            this.btnTest.Location = new Point(240, 340);
            this.btnTest.Name = "btnTest";
            this.btnTest.Size = new Size(100, 27);
            this.btnTest.Text = "Start Test";
            this.btnTest.UseVisualStyleBackColor = true;
            this.btnTest.Click += btnTest_Click;

            // lblTestStatus
            this.lblTestStatus.AutoSize = true;
            this.lblTestStatus.Location = new Point(350, 345);
            this.lblTestStatus.Name = "lblTestStatus";
            this.lblTestStatus.Size = new Size(200, 15);
            this.lblTestStatus.Text = "";

            // btnDisconnect
            this.btnDisconnect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            this.btnDisconnect.Location = new Point(672, 340);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Size = new Size(100, 27);
            this.btnDisconnect.Text = "Disconnect";
            this.btnDisconnect.UseVisualStyleBackColor = true;
            this.btnDisconnect.Click += btnDisconnect_Click;

            // DeviceDetailsForm
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(784, 450);
            this.Controls.Add(this.lblTestStatus);
            this.Controls.Add(this.btnDisconnect);
            this.Controls.Add(this.btnTest);
            this.Controls.Add(this.cmbInterval);
            this.Controls.Add(this.lblInterval);
            this.Controls.Add(this.txtCharacteristicDetails);
            this.Controls.Add(this.cmbCharacteristics);
            this.Controls.Add(this.lblCharacteristics);
            this.Controls.Add(this.cmbServices);
            this.Controls.Add(this.lblServices);
            this.Controls.Add(this.lblConnectionStatus);
            this.Controls.Add(this.lblDevice);
            this.Name = "DeviceDetailsForm";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "Device Services and Characteristics";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private async void cmbServices_SelectedIndexChanged(object? sender, EventArgs e)
        {
            cmbCharacteristics.Items.Clear();
            currentCharacteristics.Clear();
            txtCharacteristicDetails.Clear();

            if (cmbServices.SelectedItem == null) return;

            string selectedServiceUuid = cmbServices.SelectedItem.ToString() ?? "";
            if (!Guid.TryParse(selectedServiceUuid, out Guid serviceGuid)) return;

            if (!services.TryGetValue(serviceGuid, out GattDeviceService? service)) return;

            try
            {
                var result = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached);
                if (result.Status == GattCommunicationStatus.Success)
                {
                    foreach (var characteristic in result.Characteristics)
                    {
                        currentCharacteristics[characteristic.Uuid] = characteristic;
                        cmbCharacteristics.Items.Add(characteristic.Uuid.ToString());
                    }

                    if (cmbCharacteristics.Items.Count > 0)
                    {
                        cmbCharacteristics.SelectedIndex = 0;
                    }
                }
                else
                {
                    txtCharacteristicDetails.Text = $"Failed to get characteristics: {result.Status}";
                }
            }
            catch (Exception ex)
            {
                txtCharacteristicDetails.Text = $"Error getting characteristics: {ex.Message}";
            }
        }

        private void cmbCharacteristics_SelectedIndexChanged(object? sender, EventArgs e)
        {
            txtCharacteristicDetails.Clear();

            if (cmbCharacteristics.SelectedItem == null) return;

            string selectedCharUuid = cmbCharacteristics.SelectedItem.ToString() ?? "";
            if (!Guid.TryParse(selectedCharUuid, out Guid charGuid)) return;

            if (!currentCharacteristics.TryGetValue(charGuid, out GattCharacteristic? characteristic)) return;

            var details = new System.Text.StringBuilder();
            details.AppendLine($"UUID: {characteristic.Uuid}");
            details.AppendLine($"Properties: {characteristic.CharacteristicProperties}");
            details.AppendLine($"Protection Level: {characteristic.ProtectionLevel}");
            details.AppendLine();
            details.AppendLine("Properties Details:");
            details.AppendLine($"  Read: {characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Read)}");
            details.AppendLine($"  Write: {characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write)}");
            details.AppendLine($"  Write Without Response: {characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse)}");
            details.AppendLine($"  Notify: {characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify)}");
            details.AppendLine($"  Indicate: {characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Indicate)}");
            details.AppendLine($"  Broadcast: {characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Broadcast)}");

            txtCharacteristicDetails.Text = details.ToString();
        }

        private void btnDisconnect_Click(object? sender, EventArgs e)
        {
            StopTest();
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopTest();

            foreach (var service in services.Values)
            {
                service.Dispose();
            }
            services.Clear();
            currentCharacteristics.Clear();

            base.OnFormClosing(e);
        }

        private void btnTest_Click(object? sender, EventArgs e)
        {
            if (isTestRunning)
            {
                StopTest();
            }
            else
            {
                StartTest();
            }
        }

        private void StartTest()
        {
            if (cmbCharacteristics.SelectedItem == null)
            {
                MessageBox.Show("Please select a characteristic first.", "No Characteristic Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedCharUuid = cmbCharacteristics.SelectedItem.ToString() ?? "";
            if (!Guid.TryParse(selectedCharUuid, out Guid charGuid)) return;

            if (!currentCharacteristics.TryGetValue(charGuid, out GattCharacteristic? characteristic)) return;

            if (!characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write) &&
                !characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse))
            {
                MessageBox.Show("Selected characteristic does not support Write operations.", "Write Not Supported", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int interval = (int)(cmbInterval.SelectedItem ?? 100);
            writeCount = 0;
            totalBytesWritten = 0;
            testStartTime = DateTime.UtcNow;
            isTestRunning = true;
            isWriting = false;
            activeTestCharacteristic = characteristic;

            testCts = new CancellationTokenSource();

            btnTest.Text = "Stop Test";
            cmbServices.Enabled = false;
            cmbCharacteristics.Enabled = false;
            cmbInterval.Enabled = false;
            lblTestStatus.Text = "Test running... Writes: 0";

            _ = RunTestLoopAsync(interval, testCts.Token);
        }

        private async Task RunTestLoopAsync(int intervalMs, CancellationToken token)
        {
            var stopwatch = Stopwatch.StartNew();
            long nextTickMs = 0;

            while (!token.IsCancellationRequested)
            {
                nextTickMs += intervalMs;
                long waitMs = nextTickMs - stopwatch.ElapsedMilliseconds;
                if (waitMs > 0)
                {
                    await Task.Delay((int)waitMs, token).ConfigureAwait(false);
                }

                if (token.IsCancellationRequested) break;

                var characteristic = activeTestCharacteristic;
                if (characteristic == null) break;

                try
                {
                    byte randomByte;
                    do
                    {
                        randomByte = (byte)random.Next(0, 256);
                    } while (randomByte == 0x05);

                    var writer = new DataWriter();
                    writer.WriteByte(randomByte);

                    GattWriteOption writeOption = characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse)
                        ? GattWriteOption.WriteWithoutResponse
                        : GattWriteOption.WriteWithResponse;

                    var result = await characteristic.WriteValueAsync(writer.DetachBuffer(), writeOption);

                    if (result == GattCommunicationStatus.Success)
                    {
                        if (writeCount == 0)
                        {
                            testStartTime = DateTime.UtcNow;
                        }
                        writeCount++;
                        totalBytesWritten++;
                        double elapsedSeconds = (DateTime.UtcNow - testStartTime).TotalSeconds;
                        double bytesPerSecond = elapsedSeconds > 0 ? totalBytesWritten / elapsedSeconds : 0;
                        byte lastByte = randomByte;
                        this.Invoke(() => lblTestStatus.Text = $"Test running... Writes: {writeCount} (Last: 0x{lastByte:X2}) | {bytesPerSecond:F1} B/s");
                    }
                    else
                    {
                        this.Invoke(() => { lblTestStatus.Text = $"Write failed: {result}. Writes: {writeCount}"; StopTest(); });
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    this.Invoke(() => { lblTestStatus.Text = $"Error: {ex.Message}"; StopTest(); });
                    break;
                }
            }
        }

        private void StopTest()
        {
            if (testCts != null)
            {
                testCts.Cancel();
                testCts.Dispose();
                testCts = null;
            }

            isTestRunning = false;
            isWriting = false;
            activeTestCharacteristic = null;
            btnTest.Text = "Start Test";
            cmbServices.Enabled = true;
            cmbCharacteristics.Enabled = true;
            cmbInterval.Enabled = true;
            lblTestStatus.Text = $"Test stopped. Total writes: {writeCount}";
        }

            }
        }
