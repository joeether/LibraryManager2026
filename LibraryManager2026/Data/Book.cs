using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibraryManager2026.Data
{
    public class Book
    {
        public int Id { get; set; }
        public string BookNumber { get; set; }
        public string Title { get; set; }
        public string AuthorFirstInitial { get; set; }
        public string AuthorLastName { get; set; }
        public string Section { get; set; }

        public bool IsCheckedOut { get; set; }
        public int? CheckedOutToId { get; set; }
        public DateTime? CheckedOutDate { get; set; }
    }
}
