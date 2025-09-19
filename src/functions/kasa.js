const { exec } = require('child_process');
const { promisify } = require('util');
const NotificationManager = require('../internal/NotificationManager.js');

const { Client } = require("tplink-smarthome-api");

const client = new Client();
const execAsync = promisify(exec);

/**
 * Discovers devices on the network by pinging broadcast addresses
 * @returns {Promise<void>}
 */
async function populateArpTable() {
    try {
        // Get network interfaces and ping broadcast addresses to populate ARP table
        const { stdout: routeOutput } = await execAsync('route print 0.0.0.0');
        const lines = routeOutput.split('\n');
        
        const subnets = new Set();
        for (const line of lines) {
            const match = line.match(/\s+0\.0\.0\.0\s+0\.0\.0\.0\s+(\d+\.\d+\.\d+\.\d+)/);
            if (match) {
                const gateway = match[1];
                const subnet = gateway.substring(0, gateway.lastIndexOf('.'));
                subnets.add(subnet);
            }
        }
        
        // Ping a few IPs in each subnet to populate ARP table
        const pingPromises = [];
        for (const subnet of subnets) {
            for (let i = 1; i <= 50; i++) {
                const ip = `${subnet}.${i}`;
                pingPromises.push(
                    execAsync(`ping -n 1 -w 100 ${ip}`).catch(() => {}) // Ignore failures
                );
            }
        }
        
        // Execute pings in batches to avoid overwhelming the network
        const batchSize = 20;
        for (let i = 0; i < pingPromises.length; i += batchSize) {
            const batch = pingPromises.slice(i, i + batchSize);
            await Promise.allSettled(batch);
            // Small delay between batches
            if (i + batchSize < pingPromises.length) {
                await new Promise(resolve => setTimeout(resolve, 50));
            }
        }
    } catch (error) {
        console.warn('Warning: Could not populate ARP table:', error.message);
    }
}

/**
 * Fast MAC to IP lookup using Windows ARP table
 * @param {string} macAddress - MAC address to find
 * @returns {Promise<string>} IP address of the device
 * @throws {Error} If device not found
 */
async function getIpFromMac(macAddress) {
    try {
        // First attempt: Check current ARP table
        let { stdout } = await execAsync('arp -a');
        const normalizedMac = macAddress.toLowerCase().replace(/[:-]/g, '-');
        
        let lines = stdout.split('\n');
        for (const line of lines) {
            if (line.toLowerCase().includes(normalizedMac)) {
                const ipMatch = line.match(/(\d+\.\d+\.\d+\.\d+)/);
                if (ipMatch) {
                    return ipMatch[1];
                }
            }
        }
        
        // Second attempt: Populate ARP table and try again
        console.log('Device not found in ARP table, scanning network...');
        await populateArpTable();
        
        // Check ARP table again after network scan
        ({ stdout } = await execAsync('arp -a'));
        lines = stdout.split('\n');
        for (const line of lines) {
            if (line.toLowerCase().includes(normalizedMac)) {
                const ipMatch = line.match(/(\d+\.\d+\.\d+\.\d+)/);
                if (ipMatch) {
                    return ipMatch[1];
                }
            }
        }
        
        throw new Error(`Device with MAC ${macAddress} not found in ARP table after network scan`);
    } catch (error) {
        throw new Error(`Failed to find device: ${error.message}`);
    }
}

/**
 * Alternative method: Direct device discovery using tplink-smarthome-api
 * @param {string} macAddress - MAC address to find
 * @returns {Promise<string>} IP address of the device
 */
async function discoverDeviceByMac(macAddress) {
    try {
        console.log('Attempting device discovery via TP-Link API...');
        
        // Use the client's discovery feature
        const devices = await client.startDiscovery({
            discoveryTimeout: 5000,
            deviceTypes: ['plug']
        });
        
        // Wait for discovery to complete
        await new Promise(resolve => setTimeout(resolve, 6000));
        
        // Stop discovery
        client.stopDiscovery();
        
        // Find device with matching MAC
        for (const [ip, device] of devices.entries()) {
            try {
                const deviceInfo = await device.getSysInfo();
                if (deviceInfo.mac && deviceInfo.mac.toLowerCase().replace(/[:-]/g, '') === 
                    macAddress.toLowerCase().replace(/[:-]/g, '')) {
                    return ip;
                }
            } catch (err) {
                // Skip devices that can't provide sysinfo
                continue;
            }
        }
        
        throw new Error(`Device with MAC ${macAddress} not discovered via TP-Link API`);
    } catch (error) {
        throw new Error(`Discovery failed: ${error.message}`);
    }
}

/**
 * Turns a Kasa smart plug on or off using its MAC address
 * @param {string} macAddress - The MAC address of the device
 * @returns {Promise<void>}
 */
async function turnOnOff(macAddress) {
    if (!macAddress || macAddress.trim() === '') {
        NotificationManager.showNotification('Error de configuración', 'La dirección MAC no está configurada. Por favor, configúrela en la configuración.');
        return;
    }

    try {
        let deviceIp;
        
        try {
            // First try ARP table lookup (fastest)
            deviceIp = await getIpFromMac(macAddress);
        } catch (arpError) {
            console.log('ARP lookup failed, trying device discovery...');
            
            try {
                // Fallback to device discovery
                deviceIp = await discoverDeviceByMac(macAddress);
            } catch (discoveryError) {
                throw new Error(`Could not find device: ARP lookup failed (${arpError.message}), Discovery failed (${discoveryError.message})`);
            }
        }
        
        console.log(`Found device at IP: ${deviceIp}`);
        
        const device = await client.getDevice({ host: deviceIp });
        const powerState = await device.getPowerState();
        await device.setPowerState(!powerState);
        
        NotificationManager.showNotification(`Dispositivo ${!powerState ? 'encendido' : 'apagado'}`, `El dispositivo ${deviceIp} se ha ${!powerState ? 'encendido' : 'apagado'} correctamente.`);
    } catch (error) {
        console.error(`Error controlling device with MAC ${macAddress}: ${error.message}`);
        NotificationManager.showNotification(`Error al encender/apagar el dispositivo con MAC ${macAddress}`, error.message);
    }
}

module.exports = { turnOnOff };
