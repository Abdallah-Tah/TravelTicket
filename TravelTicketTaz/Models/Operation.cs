using System;
using System.ComponentModel;

namespace TravelTicketTaz.Models
{
    public abstract class Operation : INotifyPropertyChanged
    {
        public string SOP { get; set; }
        public string OperationName { get; set; }
        public bool OperChecked { get; set; }
        public DateTime? Date { get; set; }
        public bool GoodChecked { get; set; }
        public bool ScrapChecked { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}