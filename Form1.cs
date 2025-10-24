using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Valve.VR;
using Timer = System.Windows.Forms.Timer;

namespace OpenXR
{
    public partial class Form1 : Form
    {
        private System.Windows.Forms.Timer timer;

        public Form1()
        {
            InitializeComponent();

            InitUI();

            timer = new Timer();
            timer.Interval = 2000; // 每2秒检测一次
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
           
        }

        private void InitUI()
        {
            this.Text = "OpenXR 运行时检测工具";
            this.Width = 600;
            this.Height = 200;

            Label lbl1 = new Label() { Text = "当前运行时：", Left = 20, Top = 30, Width = 120 };
            lblRuntime = new Label() { Left = 150, Top = 30, Width = 400 };

            Label lbl2 = new Label() { Text = "设备状态：", Left = 20, Top = 70, Width = 120 };
            lblDevice = new Label() { Left = 150, Top = 70, Width = 400 };

            lblController = new Label() { Text = "手柄连接状态：", Left = 20, Top = 110, Width = 120 };
            lbLController = new Label() { Left = 150, Top = 110, Width = 400 };
            lbRController = new Label() { Left = 150, Top = 140, Width = 400 };

            this.Controls.Add(lbl1);
            this.Controls.Add(lblRuntime);
            this.Controls.Add(lbl2);
            this.Controls.Add(lblDevice);
            this.Controls.Add(lblController);
            //
            this.Controls.Add(lbLController);
            this.Controls.Add(lbRController);
        }

        private Label lblRuntime;
        private Label lblDevice;
        Label lblController;

        private Label lbLController;
        private Label lbRController;
        CVRSystem cVR;
        private void Timer_Tick(object sender, EventArgs e)
        {
            string runtime = XRHelper.GetActiveOpenXRRuntime();
            //bool connected = XRHelper.IsHmdConnected();

            //// openXR 检测 和SteamVR检测（ 兼容 Pico 串流）
            //bool connected = XRHelper.IsHmdConnected() || SteamVRChecker.IsHMDConnected();
            cVR = SteamVRChecker.InitSystem();
            bool connected = SteamVRChecker.IsHMDConnected(cVR);

            lblRuntime.Text = runtime;
            lblDevice.Text = connected ? "✅ 设备已连接" : "❌ 未检测到设备";        
            
            bool isControllerConnected= SteamVRChecker.IsControllerConnected(cVR,1);
            lbLController.Text = isControllerConnected ? "✅ 左控制器已连接" : "❌未检测到左控制器 ";
            isControllerConnected = SteamVRChecker.IsControllerConnected(cVR, 2);
            lbRController.Text = isControllerConnected ? "✅ 右控制器已连接" : "❌ 未检测到右控制器";

            SteamVRChecker.GetControllerState(cVR);

            SteamVRChecker.ShutDown();
        }     
    }

    public static class XRHelper
    {
        #region 获取OpenXR运行时路径
        public static string GetActiveOpenXRRuntime()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Khronos\OpenXR\1"))
                {
                    if (key != null)
                    {
                        string runtime = key.GetValue("ActiveRuntime") as string;
                        if (!string.IsNullOrEmpty(runtime))
                        {
                            if (runtime.ToLower().Contains("steamvr"))
                                return $"SteamVR (路径: {runtime})";
                            else if (runtime.ToLower().Contains("oculus"))
                                return $"Oculus (路径: {runtime})";
                            else if (runtime.ToLower().Contains("mixedreality"))
                                return $"Windows Mixed Reality (路径: {runtime})";
                            else
                                return $"其他运行时: {runtime}";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return $"读取失败: {ex.Message}";
            }
            return "未检测到OpenXR运行时";
        }
        #endregion

        #region 调用OpenXR底层检测设备连接
        const int XR_SUCCESS = 0;
        const int XR_FORM_FACTOR_HEAD_MOUNTED_DISPLAY = 1;

        [DllImport("openxr_loader.dll", CharSet = CharSet.Ansi)]
        private static extern int xrInitialize(ref XrInstanceCreateInfo createInfo);

        [DllImport("openxr_loader.dll", CharSet = CharSet.Ansi)]
        private static extern int xrGetSystem(IntPtr instance, ref XrSystemGetInfo getInfo, out ulong systemId);

        [DllImport("openxr_loader.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int xrGetInstanceProcAddr(IntPtr instance, string name, out IntPtr function);

        [DllImport("openxr_loader.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int xrCreateInstance(ref XrInstanceCreateInfo createInfo, out IntPtr instance);



        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        struct XrInstanceCreateInfo
        {
            public int type;
            public IntPtr next;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string applicationName;
            public uint applicationVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string engineName;
            public uint engineVersion;
            public uint apiVersion;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct XrSystemGetInfo
        {
            public int type;
            public IntPtr next;
            public int formFactor;
        }


        /// <summary>
        /// OpenXR
        /// </summary>
        /// <returns></returns>
        public static bool IsHmdConnected()
        {
            try
            {
                XrInstanceCreateInfo createInfo = new XrInstanceCreateInfo
                {
                    type = 1, // XR_TYPE_INSTANCE_CREATE_INFO
                    applicationName = "XRChecker",
                    engineName = "WinFormEngine",
                    apiVersion = 1
                };

                int result = xrInitialize(ref createInfo);
                if (result != XR_SUCCESS)
                    return false;

                XrSystemGetInfo getInfo = new XrSystemGetInfo
                {
                    type = 4, // XR_TYPE_SYSTEM_GET_INFO
                    formFactor = XR_FORM_FACTOR_HEAD_MOUNTED_DISPLAY
                };

                result = xrGetSystem(IntPtr.Zero, ref getInfo, out ulong systemId);
                return result == XR_SUCCESS;
            }
            catch
            {
                return false;
            }
        }

       
        #endregion
    }

    // ==========================================================
    // 🔹 SteamVR 检测逻辑（兼容 Pico 串流）
    // ==========================================================
    public static class SteamVRChecker
    {
        public static CVRSystem InitSystem()
        {
            try
            {
                EVRInitError error = EVRInitError.None;
                var system = OpenVR.Init(ref error, EVRApplicationType.VRApplication_Utility);
                if (error != EVRInitError.None || system == null)
                    return null;    
                else
                    return system;
            }   
            catch
            {
                return null;
            }
        }


        /// <summary>
        /// 获取头盔连接Hmd 连接状态
        /// </summary>
        /// <param name="system"></param>
        /// <returns></returns>
        public static bool IsHMDConnected(CVRSystem system)
        {
            try
            {          
                //确定hmd是否连接
                bool connected = system.IsTrackedDeviceConnected(0);                                    
                return connected;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 检查手柄是否连接
        /// </summary>
        /// <param name="system"></param>
        ///  <param controllerIndex>1和2</param>
        /// <returns></returns>
        public static bool IsControllerConnected(CVRSystem system,uint controllerIndex)
        {
            try
            {                
                //确定手柄连接
                bool isControllerConnected = system.IsTrackedDeviceConnected(controllerIndex);                        
                return isControllerConnected;
            }
            catch
            {
                return false;
            }
        }


        ///获取电源状态=false：不支持获取pico电量
        public static bool GetBatteryStatus(CVRSystem system)
        {
            bool isBatterySupport = GetBatteryPercentage(system);
            Debug.WriteLine("是否支持电量：" + isBatterySupport);
            return isBatterySupport;
        }

        public static bool IsWireLessConnect(CVRSystem system)
        {
            ///不支持获取pico是否无线连接
            uint hmdIndex = OpenVR.k_unTrackedDeviceIndex_Hmd;
            bool isWireLess = GetBoolProperty(system, hmdIndex, ETrackedDeviceProperty.Prop_DeviceIsWireless_Bool);
            Debug.WriteLine("是否无线：" + isWireLess);
            return isWireLess;
        }

        /// <summary>
        /// 电量检测
        /// </summary>
        /// <param name="system"></param>
        /// <returns></returns>
        public static bool GetBatteryPercentage(CVRSystem system)
        {
            uint hmdIndex = OpenVR.k_unTrackedDeviceIndex_Hmd;
            var batterySupported = GetBoolProperty(system, hmdIndex, ETrackedDeviceProperty.Prop_DeviceProvidesBatteryStatus_Bool);

            string info = "SteamVR: ";

            if (batterySupported)
            {
                float battery = GetFloatProperty(system, hmdIndex, ETrackedDeviceProperty.Prop_DeviceBatteryPercentage_Float);
                bool charging = GetBoolProperty(system, hmdIndex, ETrackedDeviceProperty.Prop_DeviceIsCharging_Bool);
                bool sleeping = GetBoolProperty(system, hmdIndex, ETrackedDeviceProperty.Prop_IsOnDesktop_Bool);

                info += $"电量: {(battery * 100):F1}%\n";
                info += $"充电中: {(charging ? "是" : "否")}\n";
                info += $"是否休眠: {(sleeping ? "是" : "否")}\n";
            }
            else
            {
                info += "设备不支持电量检测\n";
            }


            Debug.WriteLine(info);
            return batterySupported;
        }
        private static bool GetBoolProperty(CVRSystem sys, uint deviceIndex, ETrackedDeviceProperty prop)
        {
            ETrackedPropertyError err = ETrackedPropertyError.TrackedProp_Success;

            bool isTrack = false;
            try
            {
                 isTrack= sys.GetBoolTrackedDeviceProperty(deviceIndex, prop, ref err);
            }
            catch (Exception e)
            {
                Debug.WriteLine(e.Message);
            }

            return isTrack;
        }

        private static float GetFloatProperty(CVRSystem sys, uint deviceIndex, ETrackedDeviceProperty prop)
        {
            ETrackedPropertyError err = ETrackedPropertyError.TrackedProp_Success;
            return sys.GetFloatTrackedDeviceProperty(deviceIndex, prop, ref err);
        }

        /// <summary>
        /// 获取设备类型 如：头显、手柄等 
        /// <param name="sys"></param>
        /// <param name="deviceIndex">指定设备id(0-k_unMaxTrackedDeviceCount便利检查)</param>
        /// <returns></returns>
        private static ETrackedDeviceClass GetTrackedDeviceString(CVRSystem sys, uint deviceIndex)
        {
            ETrackedDeviceClass eTrackedDevice = sys.GetTrackedDeviceClass(deviceIndex);
            return eTrackedDevice;
        }        


        /// <summary>
        /// 关闭和硬件的连接
        /// </summary>
        /// <param name="sys"></param>
        /// <param name="deviceIndex"></param>
        /// <param name="prop"></param>
        public static void  ShutDown()
        {
            OpenVR.Shutdown();
        }


        public static void GetControllerState(CVRSystem system)
        {

            for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
            {
                if (!system.IsTrackedDeviceConnected(i))
                    continue;

                var deviceClass = system.GetTrackedDeviceClass(i);
                if (deviceClass != ETrackedDeviceClass.Controller)
                    continue;

                VRControllerState_t state = new VRControllerState_t();
                if (system.GetControllerState(i, ref state, (uint)Marshal.SizeOf(typeof(VRControllerState_t))))
                {
                    // 检查Trigger键是否按下（数字按钮方式）
                    bool triggerPressed = (state.ulButtonPressed & (1UL << (int)EVRButtonId.k_EButton_SteamVR_Trigger)) != 0;

                    // 读取Trigger轴的模拟值
                    float triggerValue = state.rAxis1.x; // Axis1.x 是Trigger的模拟输入

                    string info = $"设备{i}: Trigger按下={triggerPressed}, 压力={triggerValue:F2}";
                    Debug.WriteLine(info);             
                }
            }

            //VRControllerState_t vRControllerState_T = new VRControllerState_t(); // 初始化变量
            //sys.GetControllerState(2, ref vRControllerState_T, 0);

            //ulong val= vRControllerState_T.ulButtonPressed& ButtonMaskFromId(EVRButtonId.k_EButton_SteamVR_Trigger);
            //if (val!=0)
            //{
            //    Debug.WriteLine("trigger 键按下");
            //}
            //else
            //{
            //    Debug.WriteLine("未按下trigger");
            //}
        }


        private static ulong ButtonMaskFromId(EVRButtonId buttonId)
        {
            return 1UL << (int)buttonId;
        }

    }
}

