// Global using directives

global using System;
global using System.Collections.Generic;
global using System.Data;
global using System.Data.Common;
#if MICROSOFT_DATA_SQLITE
global using Microsoft.Data.Sqlite;
#else
global using System.Data.SQLite;
#endif
global using System.Text;

global using YAF.Orm;
global using YAF.Orm.Sqlite;

global using YAF.Configuration;
global using YAF.Core.Data;
global using YAF.Core.Events;
global using YAF.Core.Extensions;
global using YAF.Types.Attributes;
global using YAF.Types.Interfaces.Data;
global using YAF.Types.Interfaces.Events;
global using YAF.Types.Models;