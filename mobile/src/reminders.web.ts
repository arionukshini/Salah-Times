// The web build is only for checking the layout, it has no notifications.
export type Permission = 'granted' | 'denied' | 'unknown';

export const getPermission = async (): Promise<Permission> => 'granted';
export const askPermission = async (): Promise<Permission> => 'granted';
export const syncReminders = async () => {};
export const keepPlanned = async () => {};
export const testReminder = async () => {};
