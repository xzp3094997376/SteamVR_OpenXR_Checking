using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Valve.VR;
using Timer = System.Windows.Forms.Timer;

namespace OpenXR
{
    public partial class Form2 : Form
    {
        public Form2()
        {
            InitializeComponent();
            
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            CheckControllers();
        }

        /// <summary>
        /// 检测硬件连接状态
        /// </summary>
        private void CheckControllers()
        {
            EVRInitError error = EVRInitError.None;
            var system = OpenVR.Init(ref error, EVRApplicationType.VRApplication_Utility);

            if (error != EVRInitError.None || system == null)
            {
                MessageBox.Show("未检测到 SteamVR 运行时");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== SteamVR 设备检测 ===");

            // 遍历所有设备
            for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
            {
                if (!system.IsTrackedDeviceConnected(i))
                    continue;

                ETrackedDeviceClass deviceClass = system.GetTrackedDeviceClass(i);
                string className = deviceClass.ToString();

                string model = GetStringProperty(system, i, ETrackedDeviceProperty.Prop_ModelNumber_String);
                string serial = GetStringProperty(system, i, ETrackedDeviceProperty.Prop_SerialNumber_String);

                if (deviceClass == ETrackedDeviceClass.HMD)
                    sb.AppendLine($"[HMD]{i}---- {model} ({serial})");

                else if (deviceClass == ETrackedDeviceClass.Controller)
                {
                    sb.AppendLine($"[手柄] {i}-----{model} ({serial})");

                    bool batterySupported = GetBoolProperty(system, i, ETrackedDeviceProperty.Prop_DeviceProvidesBatteryStatus_Bool);
                    if (batterySupported)
                    {
                        float battery = GetFloatProperty(system, i, ETrackedDeviceProperty.Prop_DeviceBatteryPercentage_Float);
                        bool charging = GetBoolProperty(system, i, ETrackedDeviceProperty.Prop_DeviceIsCharging_Bool);
                        sb.AppendLine($"  电量: {(battery * 100):F1}%  充电中: {(charging ? "是" : "否")}");
                    }
                }
            }

            MessageBox.Show(sb.ToString(), "SteamVR 设备状态");
            OpenVR.Shutdown();
        }

        private bool GetBoolProperty(CVRSystem sys, uint index, ETrackedDeviceProperty prop)
        {
            ETrackedPropertyError err = ETrackedPropertyError.TrackedProp_Success;
            return sys.GetBoolTrackedDeviceProperty(index, prop, ref err);
        }

        private float GetFloatProperty(CVRSystem sys, uint index, ETrackedDeviceProperty prop)
        {
            ETrackedPropertyError err = ETrackedPropertyError.TrackedProp_Success;
            return sys.GetFloatTrackedDeviceProperty(index, prop, ref err);
        }


        private string GetStringProperty(CVRSystem sys, uint index, ETrackedDeviceProperty prop)
        {
            ETrackedPropertyError err = ETrackedPropertyError.TrackedProp_Success;
            StringBuilder value = new StringBuilder(1024); // Allocate a buffer with sufficient size
            sys.GetStringTrackedDeviceProperty(index, prop, value, (uint)value.Capacity, ref err);
            return err == ETrackedPropertyError.TrackedProp_Success ? value.ToString() : "未知";
        }
    }
}

