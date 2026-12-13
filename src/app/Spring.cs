using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace VeqloQuick
{
    // Apple-style spring motion (apple-design skill, Emil Kowalski, MIT;
    // from Apple's Designing Fluid Interfaces, WWDC 2018).
    //
    // A spring here is parameterized the Apple way: damping ratio
    // (1.0 = critically damped, no overshoot; ~0.8 = slight bounce, only
    // after momentum) and response in seconds (how fast it reaches the
    // target; not a fixed duration). Every animation starts from the
    // current on-screen (presentation) value and carries its velocity
    // through a re-target, so motion can be interrupted and redirected
    // at any instant without a jump or a velocity "brick wall".
    public sealed class SpringValue
    {
        private double _value;
        private double _velocity;
        private double _target;
        private double _damping = 1.0;
        private double _response = 0.35;
        private bool _running;
        private bool _force;
        private TimeSpan _lastTick;
        private readonly Action<double> _apply;

        public SpringValue(double initial, Action<double> apply)
        {
            _value = initial;
            _target = initial;
            _apply = apply;
        }

        public double Value { get { return _value; } }
        public double Velocity { get { return _velocity; } }
        public bool IsRunning { get { return _running; } }

        // Jump straight to a value (initial layout, reduced motion).
        public void Set(double value)
        {
            Stop();
            _value = value;
            _target = value;
            _velocity = 0;
            _apply(_value);
        }

        public void AnimateTo(double target, double damping, double response)
        {
            AnimateTo(target, damping, response, null);
        }

        // initialVelocity: px/s (or units/s) handed off from a gesture.
        // When null, the current velocity is kept (interruptible retarget).
        public void AnimateTo(double target, double damping, double response,
            double? initialVelocity)
        {
            _target = target;
            _damping = Math.Max(0.1, damping);
            _response = Math.Max(0.05, response);
            if (initialVelocity.HasValue) _velocity = initialVelocity.Value;

            if (Motion.ReducedMotion && !_force)
            {
                // Gentler equivalent: no travel, settle immediately.
                // Callers that fade handle the cross-fade themselves.
                Set(target);
                return;
            }
            if (!_running)
            {
                _running = true;
                _lastTick = TimeSpan.Zero;
                CompositionTarget.Rendering += OnRendering;
            }
        }

        // Cross-fades are the reduced-motion path, so they run anyway.
        public void AnimateToForced(double target, double damping, double response)
        {
            _force = true;
            AnimateTo(target, damping, response, null);
            _force = false;
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            CompositionTarget.Rendering -= OnRendering;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            RenderingEventArgs args = (RenderingEventArgs)e;
            if (_lastTick == TimeSpan.Zero)
            {
                _lastTick = args.RenderingTime;
                return;
            }
            double dt = (args.RenderingTime - _lastTick).TotalSeconds;
            _lastTick = args.RenderingTime;
            if (dt <= 0) return;
            if (dt > 0.064) dt = 0.064; // tab-switch / hiccup guard

            // Semi-implicit Euler with substeps for stability at
            // snappy responses. omega = 2*pi/response (Apple mapping).
            double omega = 2.0 * Math.PI / _response;
            double stiffness = omega * omega;
            double dampingCoeff = 2.0 * _damping * omega;
            int steps = Math.Max(1, (int)Math.Ceiling(dt / (1.0 / 480.0)));
            double h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                double accel = -stiffness * (_value - _target) - dampingCoeff * _velocity;
                _velocity += accel * h;
                _value += _velocity * h;
            }

            if (Math.Abs(_value - _target) < 0.001 && Math.Abs(_velocity) < 0.01)
            {
                _value = _target;
                _velocity = 0;
                _apply(_value);
                Stop();
                return;
            }
            _apply(_value);
        }
    }

    // Shared motion helpers: press feedback on pointer-down, window
    // materialize, state cross-fades. Transform + opacity only.
    public static class Motion
    {
        // Respect the Windows animation setting (SPI_GETCLIENTAREAANIMATION
        // via SystemParameters). Read live, never cached: flipping the
        // Windows setting with a window open takes effect immediately.
        // Reduced motion = cross-fades, no springs.
        public static bool ReducedMotion
        {
            get
            {
                try { return !SystemParameters.ClientAreaAnimation; }
                catch { return false; }
            }
        }

        // One live spring per element: starting a new entrance/state
        // animation stops the previous one instead of two springs
        // fighting over the same transform/opacity.
        private static readonly ConditionalWeakTable<FrameworkElement, SpringValue>
            ElementSprings = new ConditionalWeakTable<FrameworkElement, SpringValue>();

        private static void Track(FrameworkElement element, SpringValue spring)
        {
            SpringValue previous;
            if (ElementSprings.TryGetValue(element, out previous) && previous != spring)
                previous.Stop();
            ElementSprings.Remove(element);
            ElementSprings.Add(element, spring);
        }

        private static ScaleTransform EnsureScale(FrameworkElement element)
        {
            ScaleTransform scale = element.RenderTransform as ScaleTransform;
            if (scale == null)
            {
                scale = new ScaleTransform(1, 1);
                element.RenderTransform = scale;
                element.RenderTransformOrigin = new Point(0.5, 0.5);
            }
            return scale;
        }

        // Feedback lives on the press, instantly (skill §1): scale to
        // 0.97 on pointer-down, spring back on release/leave. Keyboard
        // activation gets the same pulse via PreviewKeyDown Space/Enter.
        public static void AttachPressFeedback(FrameworkElement element)
        {
            AttachPressFeedback(element, 0.97);
        }

        public static void AttachPressFeedback(FrameworkElement element, double pressedScale)
        {
            if (element == null) return;
            ScaleTransform scale = EnsureScale(element);
            SpringValue spring = new SpringValue(1, delegate(double v)
            {
                scale.ScaleX = v;
                scale.ScaleY = v;
            });
            bool pressed = false;

            element.PreviewMouseLeftButtonDown += delegate
            {
                if (!element.IsEnabled) return;
                pressed = true;
                spring.AnimateTo(pressedScale, 1.0, 0.18);
            };
            element.PreviewMouseLeftButtonUp += delegate
            {
                if (!pressed) return;
                pressed = false;
                spring.AnimateTo(1.0, 0.8, 0.32);
            };
            element.MouseLeave += delegate
            {
                if (!pressed) return;
                pressed = false;
                spring.AnimateTo(1.0, 1.0, 0.3);
            };
            element.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Space || e.Key == Key.Enter)
                    spring.AnimateTo(pressedScale, 1.0, 0.18);
            };
            element.PreviewKeyUp += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Space || e.Key == Key.Enter)
                    spring.AnimateTo(1.0, 0.8, 0.32);
            };
            // Losing capture/focus mid-press must not leave the control
            // stuck at pressed scale.
            element.LostMouseCapture += delegate
            {
                if (!pressed) return;
                pressed = false;
                spring.AnimateTo(1.0, 1.0, 0.3);
            };
            element.LostKeyboardFocus += delegate
            {
                spring.AnimateTo(1.0, 1.0, 0.3);
            };
        }

        // Window/sheet entrance: materialize (scale + opacity together),
        // critically damped, response 0.4 (skill §4/§12).
        public static void MaterializeIn(FrameworkElement element)
        {
            if (element == null) return;
            if (ReducedMotion)
            {
                CrossFadeIn(element);
                return;
            }
            ScaleTransform scale = EnsureScale(element);
            scale.ScaleX = 0.965;
            scale.ScaleY = 0.965;
            element.Opacity = 0;
            SpringValue spring = new SpringValue(0, delegate(double t)
            {
                double s = 0.965 + 0.035 * t;
                scale.ScaleX = s;
                scale.ScaleY = s;
                element.Opacity = Math.Max(0, Math.Min(1, t));
            });
            Track(element, spring);
            spring.AnimateTo(1, 1.0, 0.42);
        }

        // State change: content rises 10px and fades in, from wherever
        // it currently is. Reduced motion: short cross-fade only.
        public static void StateIn(FrameworkElement element)
        {
            if (element == null) return;
            if (ReducedMotion)
            {
                CrossFadeIn(element);
                return;
            }
            TranslateTransform translate = element.RenderTransform as TranslateTransform;
            if (translate == null)
            {
                translate = new TranslateTransform(0, 10);
                element.RenderTransform = translate;
            }
            element.Opacity = 0;
            SpringValue spring = new SpringValue(0, delegate(double t)
            {
                translate.Y = 10 * (1 - t);
                element.Opacity = Math.Max(0, Math.Min(1, t));
            });
            Track(element, spring);
            spring.AnimateTo(1, 1.0, 0.38);
        }

        public static void CrossFadeIn(FrameworkElement element)
        {
            element.Opacity = 0;
            SpringValue spring = new SpringValue(0, delegate(double t)
            {
                element.Opacity = Math.Max(0, Math.Min(1, t));
            });
            // Bypass the reduced-motion snap: a fade is the gentle path.
            Track(element, spring);
            spring.AnimateToForced(1, 1.0, 0.25);
        }

        // Success/error badge: a small physical pop. Bounce is earned
        // here because it confirms a completed action (skill §4/§13).
        public static void Pop(FrameworkElement element)
        {
            if (element == null || ReducedMotion) return;
            ScaleTransform scale = EnsureScale(element);
            scale.ScaleX = 0.6;
            scale.ScaleY = 0.6;
            SpringValue spring = new SpringValue(0.6, delegate(double v)
            {
                scale.ScaleX = v;
                scale.ScaleY = v;
            });
            Track(element, spring);
            spring.AnimateTo(1, 0.72, 0.42);
        }
    }
}
