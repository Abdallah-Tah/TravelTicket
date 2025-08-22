using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Drawing;

namespace DynamicFrontEndTickets
{
    public class PrintObject
    {
        public string Style; //rectangle or string
        public string Text; //text to be written
        public int X;   //location for start point
        public int Y;   //location for start point
        public int W;   //width of rectangle
        public int H;   //height of rectangle
        public bool Increment;  //new line?
        public Font PrinterFont; //font to use

        public PrintObject(string text, int x, int y, bool increment, string printFont)
        {
            Style = "String";
            Text = text;
            X = x;
            Y = y;
            Increment = increment;
            if (printFont == "PF1"){
            PrinterFont = new Font("Arial", 9, FontStyle.Regular);
            }
            else if (printFont == "PF2")
            {
                PrinterFont = new Font("Arial", 9, FontStyle.Bold);
            }
            else if (printFont == "PF3")
            {
                PrinterFont = new Font("Free 3 of 9 Extended", 30, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            else if (printFont == "PF4")
            {
                PrinterFont = new Font("Arial", 9, FontStyle.Bold | FontStyle.Underline);
            }
            else if (printFont == "PF5")
            {
                PrinterFont = new Font("Arial", 8, FontStyle.Bold | FontStyle.Underline);
            }
            else if (printFont == "PF6")
            {
                PrinterFont = new Font("Arial", 9, FontStyle.Underline);
            }
            else if (printFont == "PF7")
            {
                PrinterFont = new Font("Arial", 12, FontStyle.Regular);
            }
            else if (printFont == "PF8")
            {
                PrinterFont = new Font("Free 3 of 9 Extended", 32, FontStyle.Regular, GraphicsUnit.Pixel);
            }
        }
        public PrintObject(int x, int y, int w, int h, bool increment)
        {
            Style = "Rectangle";
            X = x;
            Y = y;
            W = w;
            H = h;
            Increment = increment;
        }
 
        public string getStyle()
        {
            return Style;
        }
        public string getText()
        {
            return Text;
        }
        public int getX()
        {
            return X;
        }
        public int getY()
        {
            return Y;
        }
        public int getW()
        {
            return W;
        }
        public int getH()
        {
            return H;
        }
        public bool getIncrement()
        {
            return Increment;
        }
        public Font getFontType()
        {
            return PrinterFont;
        }
    }
}
