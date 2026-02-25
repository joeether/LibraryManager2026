using LibraryManager2026.Data;
using System.Configuration;
using System.Data;
using System.Windows;
using LibraryManager2026.Data;

namespace LibraryManager2026
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            using (var db = new LibraryContext())
            {
                db.Database.EnsureCreated();
            }
        }
    }

}
