using EasyModbus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace EvBoxScrewdrivers
{
    public static class ChooseProgramInDPC
    {
        public static bool SendRegisters(ModbusClient modbusClient, int modelSelection)
        {

            try
            {
                modbusClient.WriteSingleRegister(4006, modelSelection); 
                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd podczas ustawiania presetu DPC: {ex.Message}");
                return false;
            }
            return true;
        }
        
   
        public static bool SendRegistersMDC(ModbusClient modbusClient, int modelSelection)
        {

            try
            {

                modbusClient.WriteSingleRegister(4001, 0); // odblokowanie wkrętaka
                modbusClient.WriteSingleRegister(4008, modelSelection);
              //  modbusClient.WriteSingleRegister(3501, 100); // odblokowanie wkrętaka
                                                           //     modbusClient.WriteSingleRegister(4008, modelSelection); // odblokowanie wkrętaka


            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd podczas ustawiania presetu MDC: {ex.Message}");
                return false;
            }
            return true;
        }

    }
}
