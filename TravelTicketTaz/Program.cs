using TravelTicketTaz.Forms;

namespace TravelTicketTaz
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // Show the APS Ticket Form directly to test the travel ticket
            Application.Run(new APSTicketForm());
        }
    }
}