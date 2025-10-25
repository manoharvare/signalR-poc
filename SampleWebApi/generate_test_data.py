import csv
import random
import time
from datetime import datetime, timedelta

print("Starting generation of 10,00,000 (ten lakh) records...")
start_time = time.time()

# Define possible values for categorical fields
asset_types = ["Pump", "Valve", "Motor", "Compressor", "Filter", "Sensor", "Heater", "Fan", "Conveyor", "Control Panel", 
               "Generator", "Transformer", "Switch", "Relay", "Turbine", "Boiler", "Condenser", "Evaporator", "Exchanger", "Tank"]
               
locations = ["Building A", "Building B", "Building C", "Building D", "Building E", "Building F", "Building G", "Building H",
             "North Plant", "South Plant", "East Wing", "West Wing", "Warehouse 1", "Warehouse 2", "Warehouse 3", 
             "Production Line 1", "Production Line 2", "Production Line 3", "Utility Room", "Control Room"]
             
conditions = ["Excellent", "Good", "Fair", "Poor", "Critical"]

operators = ["John Smith", "Jane Doe", "Mike Johnson", "Sarah Williams", "Robert Brown", "Lisa Davis", "David Wilson", 
             "Emily Taylor", "James Anderson", "Jennifer Martin", "Michael Thompson", "Jessica White", "William Garcia", 
             "Elizabeth Martinez", "Christopher Robinson", "Amanda Clark", "Daniel Rodriguez", "Melissa Lewis", "Matthew Lee", 
             "Nicole Walker"]
             
manufacturers = ["FlowTech", "ValveCorp", "PowerDrive", "AirSystems", "FilterPro", "SensorTech", "HeatMaster", "AirFlow", 
                 "ConveyorSys", "ControlTech", "GenPower", "ElectroTrans", "SwitchWorks", "RelayTech", "TurbineCorp", 
                 "BoilerSystems", "CoolCondense", "EvapoTech", "ExchangerPro", "TankBuilders"]
                 
statuses = ["Active", "Maintenance Required", "Out of Service", "Scheduled Maintenance", "Under Repair"]

# Function to generate a random date within a range
def random_date(start_date, end_date):
    time_between_dates = end_date - start_date
    days_between_dates = time_between_dates.days
    random_number_of_days = random.randrange(days_between_dates)
    return start_date + timedelta(days=random_number_of_days)

# Set up the CSV file
headers = ["Asset_ID", "Asset_Type", "Location", "Installation_Date", "Last_Maintenance_Date", 
           "Next_Maintenance_Due", "Condition", "Operator", "Manufacturer", "Serial_Number", 
           "Service_Cost_USD", "Status"]

# Open the file and write the header
with open('asset_data_10lakh.csv', 'w', newline='') as csvfile:
    writer = csv.writer(csvfile)
    writer.writerow(headers)
    
    # Keep the first 10 records from the original file
    original_records = [
        ["A001", "Pump", "Building A", "2020-01-15", "2023-06-10", "2024-06-10", "Good", "John Smith", "FlowTech", "FT12345", "250.00", "Active"],
        ["A002", "Valve", "Building B", "2019-03-22", "2023-05-18", "2024-05-18", "Fair", "Jane Doe", "ValveCorp", "VC98765", "175.50", "Active"],
        ["A003", "Motor", "Building A", "2021-07-05", "2023-07-20", "2024-01-20", "Excellent", "Mike Johnson", "PowerDrive", "PD54321", "320.75", "Active"],
        ["A004", "Compressor", "Building C", "2018-11-30", "2023-04-15", "2023-10-15", "Poor", "Sarah Williams", "AirSystems", "AS45678", "450.00", "Maintenance Required"],
        ["A005", "Filter", "Building B", "2022-02-10", "2023-08-05", "2024-08-05", "Good", "Robert Brown", "FilterPro", "FP87654", "125.25", "Active"],
        ["A006", "Sensor", "Building A", "2020-09-18", "2023-03-12", "2024-03-12", "Fair", "Lisa Davis", "SensorTech", "ST34567", "95.50", "Active"],
        ["A007", "Heater", "Building D", "2019-05-25", "2023-01-30", "2024-01-30", "Good", "David Wilson", "HeatMaster", "HM65432", "275.00", "Active"],
        ["A008", "Fan", "Building C", "2021-12-03", "2023-06-22", "2024-06-22", "Excellent", "Emily Taylor", "AirFlow", "AF23456", "180.75", "Active"],
        ["A009", "Conveyor", "Building E", "2018-08-14", "2023-02-28", "2023-08-28", "Poor", "James Anderson", "ConveyorSys", "CS78901", "520.00", "Maintenance Required"],
        ["A010", "Control Panel", "Building B", "2022-04-30", "2023-07-15", "2024-07-15", "Good", "Jennifer Martin", "ControlTech", "CT56789", "350.25", "Active"]
    ]
    
    writer.writerows(original_records)
    
    # Generate 10,00,000 (ten lakh) random records in batches
    total_records = 1000000
    batch_size = 10000
    num_batches = total_records // batch_size
    
    for batch in range(num_batches):
        batch_records = []
        start_idx = 11 + (batch * batch_size)
        end_idx = start_idx + batch_size
        
        for i in range(start_idx, end_idx):
            asset_id = f"A{i:06d}"  # 6 digits to accommodate larger numbers
            asset_type = random.choice(asset_types)
            location = random.choice(locations)
            
            # Generate dates - using pre-calculated ranges for performance
            installation_year = random.randint(2018, 2022)
            installation_month = random.randint(1, 12)
            installation_day = random.randint(1, 28)  # Avoiding edge cases with month lengths
            installation_date = f"{installation_year}-{installation_month:02d}-{installation_day:02d}"
            
            maint_year = 2023
            maint_month = random.randint(1, 8)
            maint_day = random.randint(1, 28)
            last_maintenance_date = f"{maint_year}-{maint_month:02d}-{maint_day:02d}"
            
            next_maint_year = maint_year + (1 if maint_month < 6 else 0)
            next_maint_month = (maint_month + 6) % 12 or 12  # Avoid 0
            next_maint_day = maint_day
            next_maintenance_date = f"{next_maint_year}-{next_maint_month:02d}-{next_maint_day:02d}"
            
            condition = random.choice(conditions)
            operator = random.choice(operators)
            manufacturer = random.choice(manufacturers)
            serial_number = f"{manufacturer[:2].upper()}{random.randint(10000, 99999)}"
            service_cost = round(random.uniform(50, 800), 2)
            status = random.choice(statuses)
            
            record = [
                asset_id,
                asset_type,
                location,
                installation_date,
                last_maintenance_date,
                next_maintenance_date,
                condition,
                operator,
                manufacturer,
                serial_number,
                f"{service_cost:.2f}",
                status
            ]
            
            batch_records.append(record)
        
        writer.writerows(batch_records)
        
        # Print progress
        if (batch + 1) % 10 == 0 or batch == 0:
            records_so_far = (batch + 1) * batch_size + 10  # +10 for the original records
            percentage = (records_so_far / total_records) * 100
            elapsed_time = time.time() - start_time
            print(f"Progress: {records_so_far:,} records ({percentage:.1f}%) - Time elapsed: {elapsed_time:.1f} seconds")

end_time = time.time()
total_time = end_time - start_time
print(f"Generated 10,00,000 (ten lakh) asset records in asset_data_10lakh.csv")
print(f"Total time taken: {total_time:.2f} seconds")