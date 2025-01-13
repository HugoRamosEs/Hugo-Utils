const path = require('path');

const { Notification } = require('electron');

/**
 * Class to handle notifications.
 */
class NotificationManager {
    static showNotification(title, body) {
        const notification = new Notification({
            title: title,
            body: body,
            icon: path.join(__dirname, '../img/icons/icon_64px.png'),
            silent: false
        });
        
        notification.show();
    }
}

module.exports = NotificationManager;
