using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Polite;

/// <summary>
/// Represents an application-scoped context that exposes application-level services and state.
/// </summary>
/// <remarks>
/// Implementations usually surface data and operations tied to the application lifecycle, configuration,
/// or shared resources. This interface extends <see cref="IContext"/> and can be used to resolve
/// application-specific values or services.
/// </remarks>
public interface IApplicationContext : IContext { }

/// <summary>
/// Provides the default application context for accessing application-wide state and services.
/// </summary>
/// <remarks>
/// <see cref="ApplicationContext"/> derives from <see cref="ContextBase"/> to add behavior intended for
/// application-level scenarios. It is commonly used to share resources, configuration, or state between
/// components. Applications can replace it with custom implementations when different behavior is needed.
/// </remarks>
public class ApplicationContext : ContextBase, IApplicationContext { }
