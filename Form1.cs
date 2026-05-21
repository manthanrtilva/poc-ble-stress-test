using System.Collections.Concurrent;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;

namespace poc_ble_stress_test
{
    public partial class Form1 : Form
    {
        private BluetoothLEAdvertisementWatcher? watcher;
        private ConcurrentDictionary<ulong, (string name, string mac)> discoveredDevices = new();
        private ConcurrentDictionary<string, ulong> macToAddressMap = new();

        public Form1()
        {
            InitializeComponent();
            txtSearch.Text = "light";
            this.Load += async (s, e) => await ScanAsync();
        }

        private async void btnScan_Click(object? sender, EventArgs e)
        {
            await ScanAsync();
        }

        private async Task ScanAsync()
        {
            btnScan.Enabled = false;
            dataGridView1.Rows.Clear();
            discoveredDevices.Clear();
            macToAddressMap.Clear();

            try
            {
                watcher = new BluetoothLEAdvertisementWatcher
                {
                    ScanningMode = BluetoothLEScanningMode.Active
                };

                watcher.Received += Watcher_Received;

                watcher.Start();

                await Task.Delay(5000);

                watcher.Stop();
                watcher.Received -= Watcher_Received;

                MessageBox.Show($"Scan completed. Found {discoveredDevices.Count} devices.", "Scan Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during scan: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnScan.Enabled = true;
            }
        }

        private async void Watcher_Received(BluetoothLEAdvertisementWatcher? sender, BluetoothLEAdvertisementReceivedEventArgs args)
        {
            string name = args.Advertisement.LocalName;
            string macAddress = FormatBluetoothAddress(args.BluetoothAddress);

            if (string.IsNullOrEmpty(name))
            {
                name = await GetDeviceNameAsync(args.BluetoothAddress);
            }

            // Use TryAdd for atomic check-and-add operation
            if (discoveredDevices.TryAdd(args.BluetoothAddress, (name, macAddress)))
            {
                macToAddressMap.TryAdd(macAddress, args.BluetoothAddress);

                this.Invoke(() =>
                {
                    if (MatchesFilter(name, macAddress))
                    {
                        dataGridView1.Rows.Add(name, macAddress);
                    }
                });
            }
        }

        private async Task<string> GetDeviceNameAsync(ulong bluetoothAddress)
        {
            try
            {
                var device = await BluetoothLEDevice.FromBluetoothAddressAsync(bluetoothAddress);
                if (device != null)
                {
                    string name = device.Name;
                    device.Dispose();
                    return string.IsNullOrEmpty(name) ? "Unknown" : name;
                }
            }
            catch
            {
            }
            return "Unknown";
        }

        private async void dataGridView1_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];
            string macAddress = row.Cells[1].Value?.ToString() ?? "";
            string deviceName = row.Cells[0].Value?.ToString() ?? "";

            if (!macToAddressMap.TryGetValue(macAddress, out ulong bluetoothAddress))
            {
                MessageBox.Show("Device address not found. Please scan again.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await ConnectAndDiscoverServicesAsync(bluetoothAddress, deviceName);
        }

        private async Task ConnectAndDiscoverServicesAsync(ulong bluetoothAddress, string deviceName)
        {
            BluetoothLEDevice? device = null;
            try
            {
                Cursor = Cursors.WaitCursor;
                dataGridView1.Enabled = false;

                device = await BluetoothLEDevice.FromBluetoothAddressAsync(bluetoothAddress);
                if (device == null)
                {
                    MessageBox.Show("Failed to get device reference.", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var result = await device.GetGattServicesAsync(BluetoothCacheMode.Uncached);

                if (result.Status == GattCommunicationStatus.Success)
                {
                    bool gattActivated = false;

                    foreach (var service in result.Services)
                    {
                        try
                        {
                            var openResult = await service.OpenAsync(GattSharingMode.SharedReadAndWrite);

                            if (openResult == GattOpenStatus.Success || openResult == GattOpenStatus.AlreadyOpened)
                            {
                                var charResult = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached);
                                if (charResult.Status == GattCommunicationStatus.Success)
                                {
                                    foreach (var characteristic in charResult.Characteristics)
                                    {
                                        if (characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Read))
                                        {
                                            try
                                            {
                                                var readResult = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached);
                                                if (readResult.Status == GattCommunicationStatus.Success)
                                                {
                                                    gattActivated = true;
                                                    break;
                                                }
                                            }
                                            catch
                                            {
                                                continue;
                                            }
                                        }
                                    }

                                    if (gattActivated)
                                    {
                                        break;
                                    }
                                }
                            }
                        }
                        catch
                        {
                            continue;
                        }
                    }

                    if (!gattActivated)
                    {
                        MessageBox.Show("Failed to establish GATT communication with device.\n\n" +
                                      "The device requires pairing or doesn't have readable characteristics.\n\n" +
                                      "Please pair the device in Windows Bluetooth settings first.",
                                      "GATT Communication Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        device.Dispose();
                        return;
                    }

                    var detailsForm = new DeviceDetailsForm(deviceName, device.ConnectionStatus, result.Services);
                    var tempDevice = device;
                    device = null;

                    detailsForm.ShowDialog();

                    tempDevice?.Dispose();
                }
                else if (result.Status == GattCommunicationStatus.Unreachable)
                {
                    MessageBox.Show("Device is not reachable. Please make sure the device is turned on and nearby.",
                                  "Connection Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else if (result.Status == GattCommunicationStatus.ProtocolError)
                {
                    MessageBox.Show("Protocol error occurred while connecting.",
                                  "Connection Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Failed to connect: {result.Status}",
                                  "Connection Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Access denied. Please check Bluetooth permissions in Windows Settings.",
                              "Permission Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error connecting to device: {ex.Message}",
                              "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                device?.Dispose();
                Cursor = Cursors.Default;
                dataGridView1.Enabled = true;
            }
        }

        private void txtSearch_TextChanged(object? sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            dataGridView1.Rows.Clear();

            // Create a snapshot to avoid concurrent modification during iteration
            var devices = discoveredDevices.Values.ToArray();
            foreach (var device in devices)
            {
                if (MatchesFilter(device.name, device.mac))
                {
                    dataGridView1.Rows.Add(device.name, device.mac);
                }
            }
        }

        private bool MatchesFilter(string name, string macAddress)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                return true;
            }

            string filter = txtSearch.Text.Trim();
            return name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                   macAddress.Contains(filter, StringComparison.OrdinalIgnoreCase);
        }

        private string FormatBluetoothAddress(ulong bluetoothAddress)
        {
            byte[] bytes = BitConverter.GetBytes(bluetoothAddress);
            Array.Reverse(bytes);
            return string.Join(":", bytes.Skip(2).Select(b => b.ToString("X2")));
        }
    }
}
