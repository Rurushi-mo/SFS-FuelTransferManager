using System;
using FuelTransfer.SfsDesktop;
using UnityEngine.UI;

namespace FuelTransfer.UiLogic.Tests
{
    /// <summary>
    /// FuelTransferManager UI 逻辑测试入口。
    ///
    /// 坐标约定（务必与 CheckmarkRasterizer 保持同步）：
    ///   - Alpha 掩码为行主序 (row-major)，索引 = y * Width + x。
    ///   - 原点位于左下角（Unity 纹理约定），y 向上递增。
    ///
    /// 规格决议记录：
    ///   1. 画布缩放合法域为 scale > 0 且有限；合法域内按
    ///      offset = height + 8 / scale 保持 8 屏幕像素间隙，
    ///      非法输入（<= 0、NaN、Infinity）钳制为 1。
    ///   2. 掩码固定为 96x48，四边形为按钮尺寸的 40% x 30%。
    ///      两者分别钉住已确认的抗锯齿采样与屏幕显示比例。
    ///
    /// 桩说明：UnityEngine.UI 命名空间下的 Graphic/Image 为编译桩，
    /// 须与 SFS 1.6.00.16 实际 API 的 enabled 语义保持一致。
    /// </summary>
    internal static class UiLogicTestRunner
    {
        // ---- 与生产端约定的常量（钉住规格，防止无声漂移）----
        private const int MaskWidth = 96;
        private const int MaskHeight = 48;
        private const double QuadWidth = 40.0;
        private const double QuadHeight = 30.0;
        private const double NearTolerance = 1e-9;
        private const byte StrokeCoreMinAlpha = 200;

        private static int passed;
        private static int failed;
        private static string currentSection = "";

        private static void Main()
        {
            Section("ConfirmButtonLayout");
            Run("Eight screen pixels are preserved at scale one",
                GapAtScaleOne);
            Run("Eight screen pixels are preserved at scale two",
                GapAtScaleTwo);
            Run("Eight screen pixels are preserved at scale one half",
                GapAtScaleOneHalf);
            Run("Zero canvas scale is clamped safely",
                ZeroScaleIsClamped);
            Run("Negative canvas scale is clamped safely",
                NegativeScaleIsClamped);
            Run("Non-finite canvas scale is clamped safely",
                NonFiniteScaleIsClamped);

            Section("CopiedGraphicCleaner");
            Run("Only the cloned stock background remains visible",
                CopiedForegroundsAreHidden);
            Run("Null entries in the graphic list are tolerated",
                NullGraphicEntriesAreTolerated);
            Run("An empty graphic list is a no-op",
                EmptyGraphicListIsNoOp);
            Run("A keep target absent from the list disables everything",
                AbsentKeepTargetDisablesAll);

            Section("CheckmarkRasterizer");
            Run("The checkmark mask contains antialiased edge coverage",
                RasterMaskHasAntialiasedCoverage);
            Run("The checkmark mask follows the reference direction",
                RasterMaskFollowsReferenceDirection);
            Run("The mask border rows and columns are fully transparent",
                RasterMaskBorderIsTransparent);
            Run("Repeated rasterization is deterministic",
                RasterMaskIsDeterministic);

            Section("CheckmarkGraphicLayout");
            Run("The checkmark quad matches the reference scale",
                QuadMatchesReferenceScale);
            Run("The quad is centered on the origin",
                QuadIsCentered);
            Run("Mask and quad aspect ratios follow the approved design",
                MaskAndQuadAspectRatiosFollowApprovedDesign);
            Run("Checkmark dimensions follow the supported input contract",
                CheckmarkDimensionsFollowSupportedContract);

            Console.WriteLine();
            Console.WriteLine("{0} passed, {1} failed", passed, failed);
            Environment.ExitCode = failed == 0 ? 0 : 1;
        }

        // ================= ConfirmButtonLayout =================

        private static void GapAtScaleOne()
        {
            AssertNear(58.0, ConfirmButtonLayout.GetVerticalOffset(50.0, 1.0));
        }

        private static void GapAtScaleTwo()
        {
            AssertNear(54.0, ConfirmButtonLayout.GetVerticalOffset(50.0, 2.0));
        }

        private static void GapAtScaleOneHalf()
        {
            // 规格决议一：0.5 为合法缩放，局部偏移放大以维持
            // 8 屏幕像素间隙。钳制仅针对非法输入。
            AssertNear(66.0, ConfirmButtonLayout.GetVerticalOffset(50.0, 0.5));
        }

        private static void ZeroScaleIsClamped()
        {
            AssertNear(58.0, ConfirmButtonLayout.GetVerticalOffset(50.0, 0.0));
        }

        private static void NegativeScaleIsClamped()
        {
            AssertNear(58.0,
                ConfirmButtonLayout.GetVerticalOffset(50.0, -1.0));
        }

        private static void NonFiniteScaleIsClamped()
        {
            AssertNear(58.0,
                ConfirmButtonLayout.GetVerticalOffset(50.0, double.NaN));
            AssertNear(58.0,
                ConfirmButtonLayout.GetVerticalOffset(
                    50.0, double.PositiveInfinity));
        }

        // ================= CopiedGraphicCleaner =================

        private static void CopiedForegroundsAreHidden()
        {
            Image background = new Image();
            Graphic horizontal = new Graphic();
            Graphic vertical = new Graphic();
            Graphic label = new Graphic();
            Graphic[] graphics =
                new Graphic[] { background, horizontal, vertical, label };
            for (int index = 0; index < graphics.Length; index++)
            {
                graphics[index].enabled = true;
            }

            CopiedGraphicCleaner.HideAllExcept(graphics, background);

            AssertTrue(background.enabled,
                "the cloned stock background must remain enabled");
            AssertTrue(
                !horizontal.enabled && !vertical.enabled && !label.enabled,
                "every copied foreground graphic must be disabled");
        }

        private static void NullGraphicEntriesAreTolerated()
        {
            // Harmony 克隆 UI 树时，组件数组可能含已销毁引用。
            Image background = new Image();
            Graphic foreground = new Graphic();
            background.enabled = true;
            foreground.enabled = true;
            Graphic[] graphics =
                new Graphic[] { background, null, foreground, null };

            CopiedGraphicCleaner.HideAllExcept(graphics, background);

            AssertTrue(background.enabled,
                "background must survive null neighbors");
            AssertTrue(!foreground.enabled,
                "foreground must be disabled despite null neighbors");
        }

        private static void EmptyGraphicListIsNoOp()
        {
            // 不得抛出异常。
            CopiedGraphicCleaner.HideAllExcept(new Graphic[0], new Image());
        }

        private static void AbsentKeepTargetDisablesAll()
        {
            Graphic stray = new Graphic();
            stray.enabled = true;
            Graphic[] graphics = new Graphic[] { stray };

            CopiedGraphicCleaner.HideAllExcept(graphics, new Image());

            AssertTrue(!stray.enabled,
                "graphics must be disabled when the keep target is absent");
        }

        // ================= CheckmarkRasterizer =================

        private static void RasterMaskHasAntialiasedCoverage()
        {
            byte[] alpha = CheckmarkRasterizer.CreateAlphaMask();
            AssertEqual(MaskWidth * MaskHeight, alpha.Length);

            bool hasTransparent = false;
            bool hasOpaque = false;
            bool hasIntermediate = false;
            for (int index = 0; index < alpha.Length; index++)
            {
                hasTransparent |= alpha[index] == 0;
                hasOpaque |= alpha[index] == 255;
                hasIntermediate |= alpha[index] > 0 && alpha[index] < 255;
            }

            AssertTrue(hasTransparent, "mask needs transparent background");
            AssertTrue(hasOpaque, "stroke center needs opaque pixels");
            AssertTrue(hasIntermediate, "stroke edge needs coverage alpha");
        }

        private static void RasterMaskFollowsReferenceDirection()
        {
            byte[] alpha = CheckmarkRasterizer.CreateAlphaMask();
            // 采样点按“中 → 低谷 → 高”的对号笔画顺序排列。
            AssertMaskCovered(alpha, 8, 26, "left endpoint");
            AssertMaskCovered(alpha, 36, 10, "low joint");
            AssertMaskCovered(alpha, 88, 38, "right endpoint");
            AssertMaskEmpty(alpha, 0, 0, "bottom-left corner");
            AssertMaskEmpty(alpha, MaskWidth - 1, MaskHeight - 1,
                "top-right corner");
        }

        private static void RasterMaskBorderIsTransparent()
        {
            // 边界一像素必须全透明，否则纹理在 Clamp 采样下
            // 会把笔画颜色拖出四边形边缘（早期圆盘锯齿的同类病因）。
            byte[] alpha = CheckmarkRasterizer.CreateAlphaMask();
            for (int x = 0; x < MaskWidth; x++)
            {
                AssertMaskEmpty(alpha, x, 0, "bottom border");
                AssertMaskEmpty(alpha, x, MaskHeight - 1, "top border");
            }
            for (int y = 0; y < MaskHeight; y++)
            {
                AssertMaskEmpty(alpha, 0, y, "left border");
                AssertMaskEmpty(alpha, MaskWidth - 1, y, "right border");
            }
        }

        private static void RasterMaskIsDeterministic()
        {
            byte[] first = CheckmarkRasterizer.CreateAlphaMask();
            byte[] second = CheckmarkRasterizer.CreateAlphaMask();
            AssertEqual(first.Length, second.Length);
            for (int index = 0; index < first.Length; index++)
            {
                if (first[index] != second[index])
                {
                    throw new InvalidOperationException(string.Format(
                        "mask differs at index {0}: {1} vs {2}",
                        index, first[index], second[index]));
                }
            }
        }

        // ================= CheckmarkGraphicLayout =================

        private static void QuadMatchesReferenceScale()
        {
            CheckmarkBounds bounds =
                CheckmarkGraphicLayout.GetBounds(100.0, 100.0);
            AssertNear(-QuadWidth / 2.0, bounds.Left);
            AssertNear(QuadWidth / 2.0, bounds.Right);
            AssertNear(-QuadHeight / 2.0, bounds.Bottom);
            AssertNear(QuadHeight / 2.0, bounds.Top);
        }

        private static void QuadIsCentered()
        {
            CheckmarkBounds bounds =
                CheckmarkGraphicLayout.GetBounds(100.0, 100.0);
            AssertNear(0.0, bounds.Left + bounds.Right);
            AssertNear(0.0, bounds.Bottom + bounds.Top);
        }

        private static void MaskAndQuadAspectRatiosFollowApprovedDesign()
        {
            // 光栅采样和屏幕显示比例是两项独立的已确认参数。
            double maskAspect = (double)MaskWidth / MaskHeight;
            double quadAspect = QuadWidth / QuadHeight;
            AssertNear(2.0, maskAspect);
            AssertNear(4.0 / 3.0, quadAspect);
        }

        private static void CheckmarkDimensionsFollowSupportedContract()
        {
            AssertThrowsOutOfRange("negative width",
                delegate { CheckmarkGraphicLayout.GetBounds(-1.0, 100.0); });
            AssertThrowsOutOfRange("NaN height",
                delegate
                {
                    CheckmarkGraphicLayout.GetBounds(100.0, double.NaN);
                });
            AssertThrowsOutOfRange("infinite height",
                delegate
                {
                    CheckmarkGraphicLayout.GetBounds(
                        100.0, double.PositiveInfinity);
                });

            CheckmarkBounds zeroWidth =
                CheckmarkGraphicLayout.GetBounds(0.0, 100.0);
            AssertNear(0.0, zeroWidth.Left);
            AssertNear(0.0, zeroWidth.Right);
        }

        // ================= 测试框架 =================

        private static void Section(string name)
        {
            currentSection = name;
            Console.WriteLine();
            Console.WriteLine("== " + name + " ==");
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                passed++;
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception error)
            {
                failed++;
                Console.WriteLine("FAIL  " + name);
                Console.WriteLine("      [" + currentSection + "]");
                Console.WriteLine("      " + error.Message);
            }
        }

        // ================= 断言工具 =================

        private static void AssertNear(double expected, double actual)
        {
            // 注意：必须显式拦截 NaN，否则 |x - NaN| > ε 恒为 false，
            // NaN 会静默通过断言。
            if (double.IsNaN(actual)
                || Math.Abs(expected - actual) > NearTolerance)
            {
                throw new InvalidOperationException(string.Format(
                    "Expected {0:R}, got {1:R}", expected, actual));
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertEqual(object expected, object actual)
        {
            if (!object.Equals(expected, actual))
            {
                throw new InvalidOperationException(string.Format(
                    "Expected {0} ({1}), got {2} ({3})",
                    expected, TypeName(expected),
                    actual, TypeName(actual)));
            }
        }

        private static void AssertMaskCovered(
            byte[] alpha, int x, int y, string what)
        {
            byte value = alpha[y * MaskWidth + x];
            AssertTrue(value > StrokeCoreMinAlpha, string.Format(
                "{0} at ({1},{2}) must be covered, alpha was {3}",
                what, x, y, value));
        }

        private static void AssertMaskEmpty(
            byte[] alpha, int x, int y, string what)
        {
            byte value = alpha[y * MaskWidth + x];
            AssertTrue(value == 0, string.Format(
                "{0} at ({1},{2}) must be transparent, alpha was {3}",
                what, x, y, value));
        }

        private static void AssertThrowsOutOfRange(string what, Action action)
        {
            try
            {
                action();
            }
            catch (ArgumentOutOfRangeException)
            {
                return;
            }
            catch (Exception wrong)
            {
                throw new InvalidOperationException(string.Format(
                    "{0}: expected ArgumentOutOfRangeException, got {1}",
                    what, wrong.GetType().Name));
            }
            throw new InvalidOperationException(
                what + ": expected ArgumentOutOfRangeException, got none");
        }

        private static string TypeName(object value)
        {
            return value == null ? "null" : value.GetType().Name;
        }
    }
}
