using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTPlugin;
using QTTabBarLib;

namespace QTTabBar.Tests {
    // what windows send each other has to get through the binder, and nothing else.
    [TestClass]
    public class WindowMessageTests {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Assembly Library = typeof(SerializeDelegate).Assembly;

        [TestMethod]
        public void DroppedTab_KeepsItsHistoryAndSelection() {
            object message = Activator.CreateInstance(Library.GetType("QTTabBarLib.DraggedTab", true), Any, null,
                    new object[] { new IntPtr(5), (Point?)new Point(3, 4), MakeTab() }, null);
            Func<bool> sent = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), message,
                    message.GetType().GetMethod("TryQueue", Any));

            object target = RoundTrip(sent).Target;

            Assert.AreEqual(new IntPtr(5), Get(target, "tabBar"));
            Assert.AreEqual(new Point(3, 4), Get(target, "place"));
            CheckTab((QTabItem)Get(target, "tab"));
        }

        [TestMethod]
        public void MergedTabs_KeepTheirHistoryAndSelection() {
            QTabItem[] tabs = { MakeTab(), MakeTab() };
            Func<object[]> sent = () => tabs;
            QTabItem[] received = (QTabItem[])RoundTrip(sent).DynamicInvoke();
            Assert.AreEqual(2, received.Length);
            CheckTab(received[1]);
        }

        [TestMethod]
        public void Folders_AreReceived() {
            List<byte[]> folders = new List<byte[]> { new byte[] { 1, 2 }, new byte[] { 3 } };
            Func<object> sent = () => folders;
            Assert.AreEqual(3, ((List<byte[]>)RoundTrip(sent).DynamicInvoke())[1][0]);
        }

        [TestMethod]
        public void OtherTypes_AreRefused() {
            using(MemoryStream stream = new MemoryStream()) {
                new BinaryFormatter().Serialize(stream, new Uri("http://localhost/"));
                stream.Position = 0;
                BinaryFormatter formatter = MakeFormatter();
                Assert.ThrowsException<SerializationException>(() => formatter.Deserialize(stream));
            }
        }

        private static QTabItem MakeTab() {
            // the constructor needs a tab bar.
            QTabItem tab = (QTabItem)FormatterServices.GetUninitializedObject(typeof(QTabItem));
            LogData log = new LogData(@"C:\before", new byte[] { 7 }, 1, false);
            Set(tab, "currentPath", @"C:\now");
            Set(tab, "stckHistoryBackward", new Stack<LogData>(new[] { log }));
            Set(tab, "stckHistoryForward", new Stack<LogData>());
            Set(tab, "dicSelectedItems", new Dictionary<string, Address[]> { { @"C:\now", new[] { new Address(@"C:\now\file") } } });
            Set(tab, "dicFocusedItemName", new Dictionary<string, string> { { @"C:\now", "file" } });
            Set(tab, "dicScrollPercent", new Dictionary<string, double> { { @"C:\now", 40 } });
            Set(tab, "<Branches>k__BackingField", new List<LogData> { log });
            Set(tab, "<TitleTextSize>k__BackingField", new SizeF(5, 6));
            Set(tab, "<TabColor>k__BackingField", Color.FromArgb(1, 2, 3));
            tab.TabBounds = new Rectangle(1, 2, 3, 4);
            return tab;
        }

        private static void CheckTab(QTabItem tab) {
            Assert.AreEqual(@"C:\now", Get(tab, "currentPath"));
            Assert.AreEqual(@"C:\before", ((Stack<LogData>)Get(tab, "stckHistoryBackward")).Peek().Path);
            Assert.AreEqual(@"C:\now\file", ((Dictionary<string, Address[]>)Get(tab, "dicSelectedItems"))[@"C:\now"][0].Path);
            Assert.AreEqual(40, tab.GetScrollPercentAt(@"C:\now"));
            Assert.AreEqual(Color.FromArgb(1, 2, 3), tab.TabColor);
            Assert.AreEqual(new Rectangle(1, 2, 3, 4), tab.TabBounds);
        }

        private static object Get(object target, string field) {
            return target.GetType().GetField(field, Any).GetValue(target);
        }

        private static void Set(object target, string field, object value) {
            target.GetType().GetField(field, Any).SetValue(target, value);
        }

        private static BinaryFormatter MakeFormatter() {
            return new BinaryFormatter {
                Binder = (SerializationBinder)Activator.CreateInstance(
                        Library.GetType("QTTabBarLib.QTTabBarDeserializationBinder", true), true)
            };
        }

        private static Delegate RoundTrip(Delegate message) {
            using(MemoryStream stream = new MemoryStream()) {
                new BinaryFormatter().Serialize(stream, new SerializeDelegate(message));
                stream.Position = 0;
                return ((SerializeDelegate)MakeFormatter().Deserialize(stream)).Delegate;
            }
        }
    }
}
